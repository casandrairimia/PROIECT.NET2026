using CampusCanteen.Api.Domain.Auth;
using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Features.DailyMenus.CreateDailyMenu;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.IntegrationTests.DailyMenus;

public class CreateDailyMenuEndpointTests
{
    [Fact]
    public async Task Given_ValidRequest_When_CreatingMenu_Then_ReturnsCreatedAndPersistsMenu()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
        var request = new CreateDailyMenuRequest(new DateOnly(2026, 10, 29), new TimeOnly(10, 0));

        using var response = await client.PostAsJsonAsync("/api/daily-menus", request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<CreateDailyMenuResponse>();
        body.Should().NotBeNull();
        body!.Date.Should().Be(request.Date);
        body.OrderCutoff.Should().Be(request.OrderCutoff);
        body.IsPublished.Should().BeFalse();
        response.Headers.Location!.OriginalString.Should().Be($"/api/daily-menus/{body.Id}");
        var stored = (await IntegrationTestData.ReadDailyMenusAsync(factory)).Should().ContainSingle().Subject;
        stored.Id.Should().Be(body.Id);
        stored.Date.Should().Be(request.Date);
        stored.OrderCutoff.Should().Be(request.OrderCutoff);
        stored.IsPublished.Should().BeFalse();
        stored.Entries.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_DefaultDate_When_CreatingMenu_Then_ReturnsBadRequestAndStoresNothing()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
        var request = new CreateDailyMenuRequest(default, new TimeOnly(10, 0));

        using var response = await client.PostAsJsonAsync("/api/daily-menus", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be("A valid date is required.");
        (await IntegrationTestData.ReadDailyMenusAsync(factory)).Should().BeEmpty();
    }
}
