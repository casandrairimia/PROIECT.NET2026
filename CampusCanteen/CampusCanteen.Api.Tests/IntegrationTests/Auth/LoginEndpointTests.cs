using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Features.Auth.Login;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.IntegrationTests.Auth;

public class LoginEndpointTests
{
    private const string Route = "/api/v1/auth/login";

    [Fact]
    public async Task Given_VerifiedAccount_When_LoggingIn_Then_ReturnsTokenWithoutEmailingCode()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var account = await IntegrationTestData.SeedAccountAsync(factory);

        using var response = await client.PostAsJsonAsync(
            Route, new LoginRequest(account.Email, IntegrationTestData.TestPassword));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        body!.AccessToken.Split('.').Should().HaveCount(3);
        (await IntegrationTestData.ReadChallengesAsync(factory)).Should().BeEmpty();
        factory.Emails.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_RemovedVerifyRoute_When_Posting_Then_ReturnsNotFound()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/v1/auth/login/verify", new { challengeId = Guid.NewGuid(), code = "123456" });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Given_UnverifiedAccount_When_LoggingIn_Then_ReturnsForbiddenWithoutCode()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var account = await IntegrationTestData.SeedAccountAsync(factory, verified: false);

        using var response = await client.PostAsJsonAsync(
            Route, new LoginRequest(account.Email, IntegrationTestData.TestPassword));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.Content.ReadFromJsonAsync<string>())
            .Should().Be("Confirmă adresa de email înainte de autentificare.");
        (await IntegrationTestData.ReadChallengesAsync(factory)).Should().BeEmpty();
        factory.Emails.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_WrongPassword_When_LoggingIn_Then_ReturnsUnauthorizedWithoutCode()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var account = await IntegrationTestData.SeedAccountAsync(factory);

        using var response = await client.PostAsJsonAsync(Route, new LoginRequest(account.Email, "Wrong-password-1!"));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        await CampusCanteen.Api.Tests.IntegrationTests.IntegrationTestData.AssertProblemDetailsOrEmptyAsync(response);
        (await IntegrationTestData.ReadChallengesAsync(factory)).Should().BeEmpty();
        factory.Emails.Sent.Should().BeEmpty();
    }
}
