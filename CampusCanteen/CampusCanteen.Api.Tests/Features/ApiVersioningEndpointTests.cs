using CampusCanteen.Api.Domain.Auth;
using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Features.MenuItems.CreateMenuItem;
using CampusCanteen.Api.Features.MenuItems.GetMenuItemById;
using CampusCanteen.Api.Tests.Infrastructure;
using CampusCanteen.Api.Tests.IntegrationTests;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CampusCanteen.Api.Tests.Features;

public class ApiVersioningEndpointTests : IDisposable
{
    private readonly SqliteWebApplicationFactory _factory = new();
    private readonly HttpClient _client;

    public ApiVersioningEndpointTests()
    {
        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
        // Menu writes require the canteen admin role.
        IntegrationTestData.AuthenticateAs(_factory, _client, UserRole.CanteenAdmin);
    }

    [Fact]
    public async Task GivenVersionOneMenuItemRoute_WhenCreatingItem_ThenLocationUsesVersionedRoute()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/menu-items/",
            new CreateMenuItemRequest("Soup", "Vegetable soup", 12m, ["Carrot"], []));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await response.Content.ReadFromJsonAsync<CreateMenuItemResponse>();
        created.Should().NotBeNull();
        response.Headers.Location!.OriginalString.Should().Be($"/api/v1/menu-items/{created!.Id}");

        var item = await _client.GetFromJsonAsync<GetMenuItemByIdResponse>(response.Headers.Location);
        item.Should().NotBeNull();
        item!.Id.Should().Be(created.Id);
    }

    [Fact]
    public async Task GivenVersionOneDailyMenuRoute_WhenCreatingMenu_ThenLocationUsesVersionedRoute()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/daily-menus/", new
        {
            Date = "2026-10-30",
            OrderCutoff = "10:00:00"
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().NotBeNull();
        response.Headers.Location!.OriginalString.Should().StartWith("/api/v1/daily-menus/");
        (await _client.GetAsync(response.Headers.Location)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GivenUnsupportedVersion_WhenGettingMenuItems_ThenReturnsNotFound()
    {
        var response = await _client.GetAsync("/api/v2/menu-items/");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
