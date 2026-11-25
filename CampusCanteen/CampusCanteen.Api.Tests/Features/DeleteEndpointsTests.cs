using CampusCanteen.Api.Domain.Auth;
using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Features.DailyMenus.DeleteDailyMenu;
using CampusCanteen.Api.Features.MenuItems.DeleteMenuItem;
using Microsoft.AspNetCore.Mvc.Testing;
using CampusCanteen.Api.Tests.Infrastructure;
using CampusCanteen.Api.Tests.IntegrationTests;

namespace CampusCanteen.Api.Tests.Features;

public class DeleteEndpointsTests : IDisposable
{
    private readonly SqliteWebApplicationFactory _factory = new();
    private readonly HttpClient _client;

    public DeleteEndpointsTests()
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
    public async Task GivenExistingMenuItem_WhenDeletingMenuItem_ThenReturns204WithEmptyBody()
    {
        var item = await AddItem();

        var response = await _client.DeleteAsync($"/api/menu-items/{item.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsStringAsync());
        Assert.Null(await Items.GetByIdAsync(item.Id));
    }

    [Fact]
    public async Task GivenMissingMenuItem_WhenDeletingMenuItem_ThenReturns404()
    {
        var response = await _client.DeleteAsync("/api/menu-items/7d3a9c51-4e26-48b0-a572-1f8c6d2e9b99");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Menu item not found.",
            (await response.Content.ReadFromJsonAsync<DeleteMenuItemResponse>())!.Message);
    }

    [Fact]
    public async Task GivenReferencedMenuItem_WhenDeletingMenuItem_ThenReturns409AndPreservesBothResources()
    {
        var item = await AddItem();
        var menu = await AddMenu(item.Id);

        var response = await _client.DeleteAsync($"/api/menu-items/{item.Id}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("referenced", (await response.Content.ReadFromJsonAsync<DeleteMenuItemResponse>())!.Message);
        Assert.NotNull(await Items.GetByIdAsync(item.Id));
        Assert.Single((await Menus.GetByIdAsync(menu.Id))!.Entries);
    }

    [Fact]
    public async Task GivenReferencingMenuWasDeleted_WhenDeletingMenuItem_ThenSucceeds()
    {
        var item = await AddItem();
        var menu = await AddMenu(item.Id);

        Assert.Equal(HttpStatusCode.NoContent,
            (await _client.DeleteAsync($"/api/daily-menus/{menu.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,
            (await _client.DeleteAsync($"/api/menu-items/{item.Id}")).StatusCode);
    }

    [Fact]
    public async Task GivenConcurrentRequests_WhenDeletingMenuItem_ThenOnlyOneReturns204()
    {
        var item = await AddItem();
        var responses = await Task.WhenAll(
            _client.DeleteAsync($"/api/menu-items/{item.Id}"),
            _client.DeleteAsync($"/api/menu-items/{item.Id}"));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.NoContent);
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.NotFound);
        Assert.Null(await Items.GetByIdAsync(item.Id));
    }

    [Fact]
    public async Task GivenExistingDailyMenu_WhenDeletingDailyMenu_ThenRemovesMenuAndPreservesCatalogItems()
    {
        var item = await AddItem();
        var menu = await AddMenu(item.Id);

        var response = await _client.DeleteAsync($"/api/daily-menus/{menu.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsStringAsync());
        Assert.Null(await Menus.GetByIdAsync(menu.Id));
        Assert.NotNull(await Items.GetByIdAsync(item.Id));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/daily-menus/{menu.Id}")).StatusCode);
    }

    [Fact]
    public async Task GivenMissingDailyMenu_WhenDeletingDailyMenu_ThenReturns404()
    {
        var response = await _client.DeleteAsync("/api/daily-menus/7d3a9c51-4e26-48b0-a572-1f8c6d2e9b99");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Daily menu not found.",
            (await response.Content.ReadFromJsonAsync<DeleteDailyMenuResponse>())!.Message);
    }

    [Fact]
    public async Task GivenDailyMenuWasAlreadyDeleted_WhenDeletingAgain_ThenReturns404()
    {
        var menu = await AddMenu();
        Assert.Equal(HttpStatusCode.NoContent,
            (await _client.DeleteAsync($"/api/daily-menus/{menu.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await _client.DeleteAsync($"/api/daily-menus/{menu.Id}")).StatusCode);
    }

    [Theory]
    [InlineData("menu-items")]
    [InlineData("daily-menus")]
    public async Task GivenMalformedResourceId_WhenDeletingResource_ThenReturns404RatherThanCrashing(string resource)
    {
        Assert.Equal(HttpStatusCode.NotFound,
            (await _client.DeleteAsync($"/api/{resource}/not-a-guid")).StatusCode);
    }

    [Fact]
    public async Task GivenDailyMenuCreatedThroughRegisteredRoute_WhenDeletingIt_ThenUsesRegisteredRoutesAndSingletonRepository()
    {
        var created = await _client.PostAsJsonAsync("/api/daily-menus/", new
        {
            Date = "2026-10-21", OrderCutoff = "10:00:00"
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.NotNull(created.Headers.Location);

        var response = await _client.DeleteAsync(created.Headers.Location);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync(created.Headers.Location)).StatusCode);
    }

    private IMenuItemRepository Items => _factory.CreateScopedService<IMenuItemRepository>();
    private IDailyMenuRepository Menus => _factory.CreateScopedService<IDailyMenuRepository>();

    private async Task<MenuItem> AddItem()
    {
        var item = MenuItem.Create("Soup", "Vegetable soup", 12m, ["Ingredient"], []).Value;
        Assert.True((await Items.AddAsync(item)).IsSuccess);
        return item;
    }

    private async Task<DailyMenu> AddMenu(Guid? itemId = null)
    {
        var menu = DailyMenu.Create(new DateOnly(2026, 10, 21), new TimeOnly(10, 0)).Value;
        if (itemId is not null)
            menu.AddEntry(DailyMenuEntry.Create(itemId.Value, 10).Value);
        Assert.True((await Menus.AddAsync(menu)).IsSuccess);
        return menu;
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
