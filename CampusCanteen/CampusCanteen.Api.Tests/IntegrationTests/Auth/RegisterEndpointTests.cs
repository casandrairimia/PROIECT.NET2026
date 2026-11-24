using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Features.Auth.Register;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.IntegrationTests.Auth;

public class RegisterEndpointTests
{
    private const string Route = "/api/v1/auth/register";

    [Fact]
    public async Task Given_StudentEmail_When_Registering_Then_ReturnsCreatedAndEmailsVerificationCode()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            Route, new { email = "ana@student.uaic.ro", password = IntegrationTestData.TestPassword });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<RegisterResponse>();
        var account = (await IntegrationTestData.ReadAccountsAsync(factory)).Should().ContainSingle().Which;
        var challenge = (await IntegrationTestData.ReadChallengesAsync(factory)).Should().ContainSingle().Which;
        body.Should().Be(new RegisterResponse(account.Id, false, challenge.Id, challenge.ExpiresAt));
        account.Role.Should().Be(UserRole.Student);
        account.EmailVerifiedAt.Should().BeNull();
        challenge.Purpose.Should().Be(OtpPurpose.EmailVerification);
        challenge.CodeHash.Should().NotContain(SqliteWebApplicationFactory.OtpCode);
        var email = factory.Emails.Sent.Should().ContainSingle().Which;
        email.To.Should().Be("ana@student.uaic.ro");
        email.Body.Should().Contain(SqliteWebApplicationFactory.OtpCode);
    }

    [Fact]
    public async Task Given_NonStudentEmail_When_Registering_Then_ReturnsBadRequestWithoutAccountOrEmail()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            Route, new { email = "ana@uaic.ro", password = IntegrationTestData.TestPassword });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Contain("Folosește o adresă de email @student.uaic.ro.");
        (await IntegrationTestData.ReadAccountsAsync(factory)).Should().BeEmpty();
        (await IntegrationTestData.ReadChallengesAsync(factory)).Should().BeEmpty();
        factory.Emails.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_ExistingEmail_When_Registering_Then_ReturnsConflictWithoutNewCode()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var existing = await IntegrationTestData.SeedAccountAsync(factory, verified: false);

        using var response = await client.PostAsJsonAsync(
            Route, new { email = existing.Email, password = IntegrationTestData.TestPassword });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.Content.ReadAsStringAsync()).Should().Contain("Există deja un cont cu acest email.");
        (await IntegrationTestData.ReadAccountsAsync(factory)).Should().ContainSingle().Which.Id.Should().Be(existing.Id);
        (await IntegrationTestData.ReadChallengesAsync(factory)).Should().BeEmpty();
        factory.Emails.Sent.Should().BeEmpty();
    }
}
