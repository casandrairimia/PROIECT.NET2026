using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Features.Auth.ResendOtp;
using CampusCanteen.Api.Tests.Fakes;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.IntegrationTests.Auth;

public class ResendOtpEndpointTests
{
    private const string Route = "/api/v1/auth/resend-code";
    private static readonly DateTimeOffset Now = new(2026, 11, 23, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Given_CooldownPassed_When_Resending_Then_ReturnsNewChallengeAndRevokesOldOne()
    {
        var time = new ManualTimeProvider(Now);
        using var factory = new SqliteWebApplicationFactory(time);
        using var client = factory.CreateClient();
        var account = await IntegrationTestData.SeedAccountAsync(factory, verified: false);
        var previous = await IntegrationTestData.SeedChallengeAsync(factory, account, OtpPurpose.EmailVerification);
        time.SetUtcNow(Now.AddMinutes(1));

        using var response = await client.PostAsJsonAsync(Route, new ResendOtpRequest(previous.Id));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<ResendOtpResponse>();
        var stored = await IntegrationTestData.ReadChallengesAsync(factory);
        stored.Should().HaveCount(2);
        stored[0].Id.Should().Be(previous.Id);
        stored[0].ConsumedAt.Should().Be(Now.AddMinutes(1));
        stored[1].Purpose.Should().Be(OtpPurpose.EmailVerification);
        stored[1].ConsumedAt.Should().BeNull();
        body.Should().Be(new ResendOtpResponse(stored[1].Id, Now.AddMinutes(16)));
        factory.Emails.Sent.Should().ContainSingle().Which.To.Should().Be(account.Email);
    }

    [Fact]
    public async Task Given_CooldownNotPassed_When_Resending_Then_ReturnsConflictWithoutNewCode()
    {
        var time = new ManualTimeProvider(Now);
        using var factory = new SqliteWebApplicationFactory(time);
        using var client = factory.CreateClient();
        var account = await IntegrationTestData.SeedAccountAsync(factory);
        var previous = await IntegrationTestData.SeedChallengeAsync(factory, account, OtpPurpose.Login);
        time.SetUtcNow(Now.AddSeconds(30));

        using var response = await client.PostAsJsonAsync(Route, new ResendOtpRequest(previous.Id));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be("Poți cere un cod nou după un minut.");
        (await IntegrationTestData.ReadChallengesAsync(factory)).Should().ContainSingle()
            .Which.ConsumedAt.Should().BeNull();
        factory.Emails.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_UnknownChallenge_When_Resending_Then_ReturnsNotFound()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(Route, new ResendOtpRequest(Guid.NewGuid()));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.Content.ReadFromJsonAsync<string>())
            .Should().Be("Codul nu există. Reia înregistrarea sau autentificarea.");
        (await IntegrationTestData.ReadChallengesAsync(factory)).Should().BeEmpty();
        factory.Emails.Sent.Should().BeEmpty();
    }
}
