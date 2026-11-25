using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Features.Auth.VerifyLogin;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.IdentityModel.JsonWebTokens;

namespace CampusCanteen.Api.Tests.IntegrationTests.Auth;

public class VerifyLoginEndpointTests
{
    private const string Route = "/api/v1/auth/login/verify";

    [Theory]
    [InlineData(UserRole.Student)]
    [InlineData(UserRole.CanteenAdmin)]
    [InlineData(UserRole.KitchenStaff)]
    public async Task Given_CorrectCode_When_VerifyingLogin_Then_ReturnsTokenWithAccountRole(UserRole role)
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var account = await IntegrationTestData.SeedAccountAsync(factory, role: role);
        var challenge = await IntegrationTestData.SeedChallengeAsync(factory, account, OtpPurpose.Login);

        using var response = await client.PostAsJsonAsync(
            Route, new VerifyLoginRequest(challenge.Id, SqliteWebApplicationFactory.OtpCode));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<VerifyLoginResponse>();
        var token = new JsonWebToken(body!.AccessToken);
        token.Subject.Should().Be(account.Id.ToString());
        token.GetClaim("role").Value.Should().Be(role.ToString());
        (await IntegrationTestData.ReadChallengesAsync(factory)).Single().ConsumedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Given_UsedCode_When_VerifyingLoginAgain_Then_ReturnsUnauthorized()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var account = await IntegrationTestData.SeedAccountAsync(factory);
        var challenge = await IntegrationTestData.SeedChallengeAsync(factory, account, OtpPurpose.Login);
        var request = new VerifyLoginRequest(challenge.Id, SqliteWebApplicationFactory.OtpCode);
        using var first = await client.PostAsJsonAsync(Route, request);

        using var response = await client.PostAsJsonAsync(Route, request);

        first.StatusCode.Should().Be(HttpStatusCode.OK);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be("Codul a fost deja folosit. Cere un cod nou.");
        (await IntegrationTestData.ReadChallengesAsync(factory)).Single().Attempts.Should().Be(0);
    }

    [Fact]
    public async Task Given_WrongCode_When_VerifyingLogin_Then_ReturnsUnauthorizedAndStoresAttempt()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var account = await IntegrationTestData.SeedAccountAsync(factory);
        var challenge = await IntegrationTestData.SeedChallengeAsync(factory, account, OtpPurpose.Login);

        using var response = await client.PostAsJsonAsync(Route, new VerifyLoginRequest(challenge.Id, "000000"));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be("Codul introdus nu este corect.");
        var stored = (await IntegrationTestData.ReadChallengesAsync(factory)).Single();
        stored.Attempts.Should().Be(1);
        stored.ConsumedAt.Should().BeNull();
    }
}
