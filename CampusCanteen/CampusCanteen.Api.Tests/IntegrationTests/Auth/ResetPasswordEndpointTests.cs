using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Features.Auth.Login;
using CampusCanteen.Api.Features.Auth.ResetPassword;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.IntegrationTests.Auth;

public class ResetPasswordEndpointTests
{
    private const string Route = "/api/v1/auth/password/reset";
    private const string NewPassword = "Parola-noua-123!";

    [Fact]
    public async Task Given_CorrectCode_When_ResettingPassword_Then_NewPasswordLogsInAndOldOneIsRejected()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var account = await IntegrationTestData.SeedAccountAsync(factory);
        var challenge = await IntegrationTestData.SeedChallengeAsync(factory, account, OtpPurpose.PasswordChange);

        using var response = await client.PostAsJsonAsync(
            Route, new ResetPasswordRequest(challenge.Id, SqliteWebApplicationFactory.OtpCode, NewPassword));
        using var newLogin = await client.PostAsJsonAsync(
            "/api/v1/auth/login", new LoginRequest(account.Email, NewPassword));
        using var oldLogin = await client.PostAsJsonAsync(
            "/api/v1/auth/login", new LoginRequest(account.Email, IntegrationTestData.TestPassword));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await CampusCanteen.Api.Tests.IntegrationTests.IntegrationTestData.AssertProblemDetailsOrEmptyAsync(response);
        newLogin.StatusCode.Should().Be(HttpStatusCode.OK);
        oldLogin.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await IntegrationTestData.ReadChallengesAsync(factory))
            .Single(stored => stored.Purpose == OtpPurpose.PasswordChange).ConsumedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Given_UsedCode_When_ResettingPasswordAgain_Then_ReturnsUnauthorized()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var account = await IntegrationTestData.SeedAccountAsync(factory);
        var challenge = await IntegrationTestData.SeedChallengeAsync(factory, account, OtpPurpose.PasswordChange);
        var request = new ResetPasswordRequest(challenge.Id, SqliteWebApplicationFactory.OtpCode, NewPassword);
        using var first = await client.PostAsJsonAsync(Route, request);
        var hashAfterReset = (await IntegrationTestData.ReadAccountsAsync(factory)).Single().PasswordHash;

        using var response = await client.PostAsJsonAsync(Route, request with { NewPassword = "Alta-parola-456!" });

        first.StatusCode.Should().Be(HttpStatusCode.NoContent);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be("Codul a fost deja folosit. Cere un cod nou.");
        (await IntegrationTestData.ReadAccountsAsync(factory)).Single().PasswordHash.Should().Be(hashAfterReset);
    }

    [Fact]
    public async Task Given_WrongCode_When_ResettingPassword_Then_ReturnsUnauthorizedAndKeepsPassword()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var account = await IntegrationTestData.SeedAccountAsync(factory);
        var challenge = await IntegrationTestData.SeedChallengeAsync(factory, account, OtpPurpose.PasswordChange);

        using var response = await client.PostAsJsonAsync(
            Route, new ResetPasswordRequest(challenge.Id, "000000", NewPassword));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be("Codul introdus nu este corect.");
        (await IntegrationTestData.ReadAccountsAsync(factory)).Single().PasswordHash.Should().Be(account.PasswordHash);
        (await IntegrationTestData.ReadChallengesAsync(factory)).Single().Attempts.Should().Be(1);
    }

    [Fact]
    public async Task Given_WeakPassword_When_ResettingPassword_Then_ReturnsBadRequestAndKeepsCodeUnused()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var account = await IntegrationTestData.SeedAccountAsync(factory);
        var challenge = await IntegrationTestData.SeedChallengeAsync(factory, account, OtpPurpose.PasswordChange);

        using var response = await client.PostAsJsonAsync(
            Route, new ResetPasswordRequest(challenge.Id, SqliteWebApplicationFactory.OtpCode, "scurta"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<string>())
            .Should().Be("Parola trebuie să aibă între 12 și 128 de caractere.");
        (await IntegrationTestData.ReadAccountsAsync(factory)).Single().PasswordHash.Should().Be(account.PasswordHash);
        var stored = (await IntegrationTestData.ReadChallengesAsync(factory)).Single();
        stored.ConsumedAt.Should().BeNull();
        stored.Attempts.Should().Be(0);
    }

    [Fact]
    public async Task Given_LoginCode_When_ResettingPassword_Then_ReturnsUnauthorized()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var account = await IntegrationTestData.SeedAccountAsync(factory);
        var challenge = await IntegrationTestData.SeedChallengeAsync(factory, account, OtpPurpose.Login);

        using var response = await client.PostAsJsonAsync(
            Route, new ResetPasswordRequest(challenge.Id, SqliteWebApplicationFactory.OtpCode, NewPassword));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be("Codul nu este valid. Cere un cod nou.");
        (await IntegrationTestData.ReadAccountsAsync(factory)).Single().PasswordHash.Should().Be(account.PasswordHash);
    }
}
