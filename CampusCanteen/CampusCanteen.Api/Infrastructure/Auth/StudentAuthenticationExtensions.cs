using System.Security.Cryptography;
using CampusCanteen.Api.Common.Auth;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace CampusCanteen.Api.Infrastructure.Auth;

public static class StudentAuthenticationExtensions
{
    public static IServiceCollection AddStudentAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var configuredKey = configuration["Jwt:SigningKey"];
        var key = string.IsNullOrEmpty(configuredKey)
            ? RandomNumberGenerator.GetBytes(32)
            : Convert.FromBase64String(configuredKey);

        if (key.Length < 32)
            throw new InvalidOperationException("Jwt:SigningKey must contain at least 32 bytes.");

        var signingKey = new SymmetricSecurityKey(key);
        services.AddSingleton(new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256));
        services.AddScoped<IStudentLoginSecurity, StudentLoginSecurity>();
        services.AddScoped<IEmailVerificationCodes, EmailVerificationCodes>();
        services.AddAuthorization();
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
                    ClockSkew = TimeSpan.Zero
                };
            });

        return services;
    }
}
