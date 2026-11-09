using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Features.Auth.Login;
using CampusCanteen.Api.Features.Auth.Register;
using CampusCanteen.Api.Infrastructure.Auth;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Tests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CampusCanteen.Api.Tests.IntegrationTests.Auth;

public sealed class EmailVerificationEndpointTests
{
    [Fact]
    public async Task Given_OtpDisabled_When_Registering_Then_LoginWorksImmediately()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        const string root = "/api/v1/auth";
        var credentials = new
        {
            email = "login-test@student.uaic.ro",
            password = "Test-only-password-123!"
        };

        using var registered = await client.PostAsJsonAsync(root + "/register", credentials);
        Assert.Equal(HttpStatusCode.Created, registered.StatusCode);

        using var login = await client.PostAsJsonAsync(root + "/login", credentials);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(
            (await login.Content.ReadFromJsonAsync<LoginResponse>())?.AccessToken));

        using var verify = await client.PostAsJsonAsync(
            root + "/verify-email", new { credentials.email, code = "123456" });
        Assert.Equal(HttpStatusCode.NotFound, verify.StatusCode);

        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        var account = await db.StudentAccounts.AsNoTracking().SingleAsync();
        Assert.Null(account.EmailVerifiedAt);
        Assert.Null(account.EmailVerificationHash);
    }

    [Fact]
    public async Task Given_NewAccount_When_VerifyingEmail_Then_CodeIsConsumedAndLoginIssuesJwt()
    {
        using var factory = new SqliteWebApplicationFactory();
        var delivery = new CapturedDelivery();
        using var host = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Auth:EmailVerificationEnabled", "true");
            builder.ConfigureServices(services =>
            {
                services.AddScoped<EmailVerificationCodes>();
                services.AddScoped<IEmailVerificationCodes>(provider =>
                    new CapturingCodes(provider.GetRequiredService<EmailVerificationCodes>(), delivery));
            });
        });
        using var client = host.CreateClient();
        const string root = "/api/v1/auth";
        const string email = "otp-test@student.uaic.ro";
        var credentials = new { email, password = "Test-only-password-123!" };

        using var registered = await client.PostAsJsonAsync(root + "/register", credentials);
        Assert.Equal(HttpStatusCode.Created, registered.StatusCode);
        var account = await registered.Content.ReadFromJsonAsync<RegisterResponse>();
        Assert.NotNull(account);
        Assert.False(account.EmailVerified);
        Assert.NotNull(delivery.Code);

        using var before = await client.PostAsJsonAsync(root + "/login", credentials);
        Assert.Equal(HttpStatusCode.Unauthorized, before.StatusCode);

        var wrongCode = delivery.Code == "000000" ? "111111" : "000000";
        using var invalid = await client.PostAsJsonAsync(root + "/verify-email", new { email, code = wrongCode });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        var verification = new { email, code = delivery.Code };
        using var verified = await client.PostAsJsonAsync(root + "/verify-email", verification);
        Assert.Equal(HttpStatusCode.NoContent, verified.StatusCode);
        using var reused = await client.PostAsJsonAsync(root + "/verify-email", verification);
        Assert.Equal(HttpStatusCode.BadRequest, reused.StatusCode);

        using var loggedIn = await client.PostAsJsonAsync(root + "/login", credentials);
        Assert.Equal(HttpStatusCode.OK, loggedIn.StatusCode);
        var login = await loggedIn.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);
        var jwt = new Microsoft.IdentityModel.JsonWebTokens.JsonWebToken(login.AccessToken);
        Assert.Equal(account.StudentId.ToString(), jwt.Subject);

        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusCanteenDbContext>();
        var persisted = await db.StudentAccounts.AsNoTracking().SingleAsync();
        Assert.NotNull(persisted.EmailVerifiedAt);
        Assert.Null(persisted.EmailVerificationHash);
    }

    private sealed class CapturedDelivery
    {
        public string? Code { get; set; }
    }

    private sealed class CapturingCodes(EmailVerificationCodes inner, CapturedDelivery delivery)
        : IEmailVerificationCodes
    {
        public bool CanDeliver => true;
        public string Create(StudentAccount account) => inner.Create(account);
        public bool Matches(StudentAccount account, string code) => inner.Matches(account, code);

        public Task<bool> SendAsync(string email, string code, CancellationToken cancellationToken)
        {
            delivery.Code = code;
            return Task.FromResult(true);
        }
    }
}
