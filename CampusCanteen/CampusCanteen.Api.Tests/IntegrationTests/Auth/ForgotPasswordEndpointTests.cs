using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Features.Auth.ForgotPassword;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.IntegrationTests.Auth;

public class ForgotPasswordEndpointTests
{
    private const string Route = "/api/v1/auth/password/forgot";

    [Fact]
    public async Task Given_VerifiedAccount_When_ForgettingPassword_Then_ReturnsChallengeAndEmailsCode()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var account = await IntegrationTestData.SeedAccountAsync(factory);

        using var response = await client.PostAsJsonAsync(Route, new ForgotPasswordRequest(account.Email));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<ForgotPasswordResponse>();
        var challenge = (await IntegrationTestData.ReadChallengesAsync(factory)).Should().ContainSingle().Which;
        body.Should().Be(new ForgotPasswordResponse(challenge.Id, challenge.ExpiresAt));
        challenge.Purpose.Should().Be(OtpPurpose.PasswordChange);
        challenge.AccountId.Should().Be(account.Id);
        var email = factory.Emails.Sent.Should().ContainSingle().Which;
        email.To.Should().Be(account.Email);
        email.Subject.Should().Be("Resetarea parolei CampusCanteen");
        email.Body.Should().Contain(SqliteWebApplicationFactory.OtpCode);
        (await IntegrationTestData.ReadAccountsAsync(factory)).Single().PasswordHash.Should().Be(account.PasswordHash);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Given_UnknownOrUnverifiedEmail_When_ForgettingPassword_Then_ReturnsOkWithoutEmail(bool accountExists)
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var email = accountExists
            ? (await IntegrationTestData.SeedAccountAsync(factory, verified: false)).Email
            : "nimeni@student.uaic.ro";

        using var response = await client.PostAsJsonAsync(Route, new ForgotPasswordRequest(email));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<ForgotPasswordResponse>();
        body!.ChallengeId.Should().NotBeEmpty();
        (await IntegrationTestData.ReadChallengesAsync(factory)).Should().BeEmpty();
        factory.Emails.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_MissingEmail_When_ForgettingPassword_Then_ReturnsBadRequest()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(Route, new ForgotPasswordRequest(" "));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be("Introdu o adresă de email validă.");
        (await IntegrationTestData.ReadChallengesAsync(factory)).Should().BeEmpty();
        factory.Emails.Sent.Should().BeEmpty();
    }
}
