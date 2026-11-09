using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Features.Auth.Login;
using CampusCanteen.Api.Features.Auth.Register;
using CampusCanteen.Api.Tests.Infrastructure;
using Microsoft.IdentityModel.JsonWebTokens;

namespace CampusCanteen.Api.Tests.IntegrationTests.Auth;

public sealed class StudentLoginEndpointTests
{
    [Fact]
    public async Task Given_NewAccount_When_LoggingIn_Then_IssuesJwtForStudent()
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
        var account = await registered.Content.ReadFromJsonAsync<RegisterResponse>();
        Assert.NotNull(account);

        using var loggedIn = await client.PostAsJsonAsync(root + "/login", credentials);
        Assert.Equal(HttpStatusCode.OK, loggedIn.StatusCode);
        var login = await loggedIn.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);
        Assert.Equal(account.StudentId.ToString(), new JsonWebToken(login.AccessToken).Subject);
    }
}
