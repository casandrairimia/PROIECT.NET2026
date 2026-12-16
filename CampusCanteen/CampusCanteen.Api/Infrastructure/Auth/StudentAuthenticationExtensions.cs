using System.Security.Cryptography;
using System.Threading.RateLimiting;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Features.Auth;
using CampusCanteen.Api.Features.Auth.Login;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace CampusCanteen.Api.Infrastructure.Auth;

public static class StudentAuthenticationExtensions
{
    public static IServiceCollection AddStudentAuthentication(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var configuredKey = configuration["Jwt:SigningKey"];
        if (string.IsNullOrWhiteSpace(configuredKey) && !environment.IsDevelopment())
            throw new InvalidOperationException("Configure Jwt:SigningKey before starting outside Development.");

        var key = string.IsNullOrWhiteSpace(configuredKey)
            ? RandomNumberGenerator.GetBytes(32)
            : Convert.FromBase64String(configuredKey);

        if (key.Length < 32)
            throw new InvalidOperationException("Jwt:SigningKey must be a Base64-encoded key of at least 32 bytes.");

        var signingKey = new SymmetricSecurityKey(key);
        services.AddSingleton(new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256));
        services.AddSingleton<IStudentLoginSecurity, StudentLoginSecurity>();
        services.AddSingleton<ILoginAttemptLockout, LoginAttemptLockout>();
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = (context, _) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter =
                        Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds))
                            .ToString(System.Globalization.CultureInfo.InvariantCulture);
                }

                return ValueTask.CompletedTask;
            };
            options.AddPolicy(LoginEndpoint.RateLimitPolicy, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 5,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }));
        });
        services.AddSingleton<IOtpGenerator, OtpGenerator>();
        services.AddScoped<OtpChallengeIssuer>();
        services.AddScoped<OtpChallengeVerifier>();
        services.AddAuthorization(options =>
        {
            options.AddPolicy(AuthPolicies.Student, policy => policy.RequireRole(AuthPolicies.Student));
            options.AddPolicy(AuthPolicies.CanteenAdmin, policy => policy.RequireRole(AuthPolicies.CanteenAdmin));
            options.AddPolicy(AuthPolicies.KitchenStaff, policy => policy.RequireRole(AuthPolicies.KitchenStaff));
        });
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = StudentLoginSecurity.Issuer,
                    ValidAudience = StudentLoginSecurity.Audience,
                    IssuerSigningKey = signingKey,
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateIssuerSigningKey = true,
                    ValidateLifetime = true,
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ClockSkew = TimeSpan.Zero,
                    RoleClaimType = AuthPolicies.RoleClaimType
                };
            });

        return services;
    }
}
