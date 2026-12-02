using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CampusCanteen.Api.Features.Auth.Login;
using CampusCanteen.Api.Features.Auth.VerifyLogin;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;

namespace CampusCanteen.Api.Tests.IntegrationTests.Auth;

public class SeededKitchenStaffLoginEndpointTests
{
    private const string Email = "bucatar1@gmail.com";
    private const string Password = "ParolaBucatar!2026";

    [Fact]
    public async Task Given_KitchenAccountInConfiguration_When_LoggingIn_Then_GetsKitchenAccess()
    {
        using var factory = new SqliteWebApplicationFactory();
        // Same database as the parent factory; only the configuration adds the kitchen account.
        using var configured = factory.WithWebHostBuilder(builder => builder
            .UseSetting("Kitchen:Accounts:0:Email", Email)
            .UseSetting("Kitchen:Accounts:0:Password", Password));
        using var client = configured.CreateClient();

        using var loggedIn = await client.PostAsJsonAsync("/api/v1/auth/login", new { email = Email, password = Password });
        loggedIn.StatusCode.Should().Be(HttpStatusCode.OK);
        var login = (await loggedIn.Content.ReadFromJsonAsync<LoginResponse>())!;
        using var confirmed = await client.PostAsJsonAsync("/api/v1/auth/login/verify",
            new VerifyLoginRequest(login.ChallengeId, SqliteWebApplicationFactory.OtpCode));
        confirmed.StatusCode.Should().Be(HttpStatusCode.OK);
        var token = (await confirmed.Content.ReadFromJsonAsync<VerifyLoginResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);

        using var kitchen = await client.GetAsync("/api/v1/kitchen/orders");
        using var menuWrite = await client.PostAsJsonAsync("/api/v1/menu-items", new { });

        // Only authorization is checked here; the listing's own query validation has its own tests.
        kitchen.StatusCode.Should().NotBe(HttpStatusCode.Unauthorized).And.NotBe(HttpStatusCode.Forbidden);
        menuWrite.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        factory.Emails.Sent.Should().ContainSingle().Which.To.Should().Be(Email);
    }
}
