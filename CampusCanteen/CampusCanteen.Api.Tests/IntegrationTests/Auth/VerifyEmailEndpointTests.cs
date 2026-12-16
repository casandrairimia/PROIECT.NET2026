using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Features.Auth.VerifyEmail;
using CampusCanteen.Api.Tests.Fakes;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.IntegrationTests.Auth;

public class VerifyEmailEndpointTests
{
    private const string Route = "/api/v1/auth/verify-email";
    private static readonly DateTimeOffset Now = new(2026, 11, 23, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Given_CorrectCode_When_VerifyingEmail_Then_ReturnsNoContentAndVerifiesAccount()
    {
        var time = new ManualTimeProvider(Now);
        using var factory = new SqliteWebApplicationFactory(time);
        using var client = factory.CreateClient();
        var account = await IntegrationTestData.SeedAccountAsync(factory, verified: false);
        var challenge = await IntegrationTestData.SeedChallengeAsync(factory, account, OtpPurpose.EmailVerification);

        using var response = await client.PostAsJsonAsync(
            Route, new VerifyEmailRequest(challenge.Id, SqliteWebApplicationFactory.OtpCode));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await CampusCanteen.Api.Tests.IntegrationTests.IntegrationTestData.AssertProblemDetailsOrEmptyAsync(response);
        (await IntegrationTestData.ReadAccountsAsync(factory)).Single().EmailVerifiedAt.Should().Be(Now);
        (await IntegrationTestData.ReadChallengesAsync(factory)).Single().ConsumedAt.Should().Be(Now);
    }

    [Fact]
    public async Task Given_WrongCode_When_VerifyingEmail_Then_ReturnsUnauthorizedAndStoresAttempt()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var account = await IntegrationTestData.SeedAccountAsync(factory, verified: false);
        var challenge = await IntegrationTestData.SeedChallengeAsync(factory, account, OtpPurpose.EmailVerification);

        using var response = await client.PostAsJsonAsync(Route, new VerifyEmailRequest(challenge.Id, "000000"));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be("Codul introdus nu este corect.");
        var stored = (await IntegrationTestData.ReadChallengesAsync(factory)).Single();
        stored.Attempts.Should().Be(1);
        stored.ConsumedAt.Should().BeNull();
        (await IntegrationTestData.ReadAccountsAsync(factory)).Single().EmailVerifiedAt.Should().BeNull();
    }

    [Fact]
    public async Task Given_ExpiredCode_When_VerifyingEmail_Then_ReturnsUnauthorizedAndKeepsAccountUnverified()
    {
        var time = new ManualTimeProvider(Now);
        using var factory = new SqliteWebApplicationFactory(time);
        using var client = factory.CreateClient();
        var account = await IntegrationTestData.SeedAccountAsync(factory, verified: false);
        var challenge = await IntegrationTestData.SeedChallengeAsync(factory, account, OtpPurpose.EmailVerification);
        time.SetUtcNow(challenge.ExpiresAt);

        using var response = await client.PostAsJsonAsync(
            Route, new VerifyEmailRequest(challenge.Id, SqliteWebApplicationFactory.OtpCode));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be("Codul a expirat. Cere un cod nou.");
        (await IntegrationTestData.ReadAccountsAsync(factory)).Single().EmailVerifiedAt.Should().BeNull();
        (await IntegrationTestData.ReadChallengesAsync(factory)).Single().ConsumedAt.Should().BeNull();
    }

    [Fact]
    public async Task Given_LoginCode_When_VerifyingEmail_Then_ReturnsUnauthorizedWithoutConsumingIt()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var account = await IntegrationTestData.SeedAccountAsync(factory, verified: false);
        var challenge = await IntegrationTestData.SeedChallengeAsync(factory, account, OtpPurpose.Login);

        using var response = await client.PostAsJsonAsync(
            Route, new VerifyEmailRequest(challenge.Id, SqliteWebApplicationFactory.OtpCode));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be("Codul nu este valid. Cere un cod nou.");
        (await IntegrationTestData.ReadChallengesAsync(factory)).Single().ConsumedAt.Should().BeNull();
        (await IntegrationTestData.ReadAccountsAsync(factory)).Single().EmailVerifiedAt.Should().BeNull();
    }

    [Fact]
    public async Task Given_MalformedCode_When_VerifyingEmail_Then_ReturnsBadRequestWithoutAttempt()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var account = await IntegrationTestData.SeedAccountAsync(factory, verified: false);
        var challenge = await IntegrationTestData.SeedChallengeAsync(factory, account, OtpPurpose.EmailVerification);

        using var response = await client.PostAsJsonAsync(Route, new VerifyEmailRequest(challenge.Id, "12ab"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be("Introdu codul de 6 cifre primit pe email.");
        (await IntegrationTestData.ReadChallengesAsync(factory)).Single().Attempts.Should().Be(0);
    }
}
