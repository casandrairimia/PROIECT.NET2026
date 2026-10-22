using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Features.DailyMenus.DeleteDailyMenu;
using CampusCanteen.Api.Features.MenuItems.DeleteMenuItem;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace CampusCanteen.Api.Tests.Features;

public class DeleteEndpointsTests : IDisposable
{
    private readonly WebApplicationFactory<Program> _factory = new();
    private readonly HttpClient _client;

    public DeleteEndpointsTests()
    {
        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
    }

    [Fact]
    public async Task GivenExistingMenuItem_WhenDeleteEndpointIsCalled_ThenReturns204WithEmptyBody()
    {
        var item = AddItem();

        var response = await _client.DeleteAsync($"/api/menu-items/{item.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsStringAsync());
        Assert.Null(Items.GetById(item.Id));
    }

    [Fact]
    public async Task GivenMissingMenuItem_WhenDeleteEndpointIsCalled_ThenReturns404()
    {
        var response = await _client.DeleteAsync("/api/menu-items/7d3a9c51-4e26-48b0-a572-1f8c6d2e9b99");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Menu item not found.",
            (await response.Content.ReadFromJsonAsync<DeleteMenuItemResponse>())!.Message);
    }

    [Fact]
    public async Task GivenReferencedMenuItem_WhenDeleteEndpointIsCalled_ThenReturns400AndPreservesBothResources()
    {
        var item = AddItem();
        var menu = AddMenu(item.Id);

        var response = await _client.DeleteAsync($"/api/menu-items/{item.Id}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("referenced", (await response.Content.ReadFromJsonAsync<DeleteMenuItemResponse>())!.Message);
        Assert.NotNull(Items.GetById(item.Id));
        Assert.Single(Menus.GetById(menu.Id)!.Entries);
    }

    [Fact]
    public async Task GivenReferencingMenuIsDeleted_WhenMenuItemIsDeleted_ThenDeletionSucceeds()
    {
        var item = AddItem();
        var menu = AddMenu(item.Id);

        Assert.Equal(HttpStatusCode.NoContent,
            (await _client.DeleteAsync($"/api/daily-menus/{menu.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,
            (await _client.DeleteAsync($"/api/menu-items/{item.Id}")).StatusCode);
    }

    [Fact]
    public async Task GivenConcurrentDeleteRequests_WhenMenuItemIsDeleted_ThenOnlyOneReturns204()
    {
        var item = AddItem();
        var responses = await Task.WhenAll(
            _client.DeleteAsync($"/api/menu-items/{item.Id}"),
            _client.DeleteAsync($"/api/menu-items/{item.Id}"));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.NoContent);
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.NotFound);
        Assert.Null(Items.GetById(item.Id));
    }

    [Fact]
    public async Task GivenExistingDailyMenu_WhenDeleteEndpointIsCalled_ThenRemovesMenuAndPreservesCatalogItems()
    {
        var item = AddItem();
        var menu = AddMenu(item.Id);

        var response = await _client.DeleteAsync($"/api/daily-menus/{menu.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsStringAsync());
        Assert.Null(Menus.GetById(menu.Id));
        Assert.NotNull(Items.GetById(item.Id));
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/daily-menus/{menu.Id}")).StatusCode);
    }

    [Fact]
    public async Task GivenMissingDailyMenu_WhenDeleteEndpointIsCalled_ThenReturns404()
    {
        var response = await _client.DeleteAsync("/api/daily-menus/7d3a9c51-4e26-48b0-a572-1f8c6d2e9b99");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Daily menu not found.",
            (await response.Content.ReadFromJsonAsync<DeleteDailyMenuResponse>())!.Message);
    }

    [Fact]
    public async Task GivenDailyMenuAlreadyDeleted_WhenDeleteEndpointIsCalledAgain_ThenReturns404()
    {
        var menu = AddMenu();
        Assert.Equal(HttpStatusCode.NoContent,
            (await _client.DeleteAsync($"/api/daily-menus/{menu.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await _client.DeleteAsync($"/api/daily-menus/{menu.Id}")).StatusCode);
    }

    [Theory]
    [InlineData("menu-items")]
    [InlineData("daily-menus")]
    public async Task GivenMalformedResourceId_WhenDeleteEndpointIsCalled_ThenReturns404RatherThanCrashing(string resource)
    {
        Assert.Equal(HttpStatusCode.NotFound,
            (await _client.DeleteAsync($"/api/{resource}/not-a-guid")).StatusCode);
    }

    [Fact]
    public async Task GivenDailyMenuCreatedThroughRegisteredRoute_WhenDeleted_ThenSingletonRepositoryReflectsDeletion()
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

    private IMenuItemRepository Items => _factory.Services.GetRequiredService<IMenuItemRepository>();
    private IDailyMenuRepository Menus => _factory.Services.GetRequiredService<IDailyMenuRepository>();

    private MenuItem AddItem()
    {
        var item = new MenuItem(new Guid("a17c4e92-6b35-4d81-9f20-7a3c5e8b1d01"),
            "Soup", "Vegetable soup", 12m, ["Ingredient"], []);
        Assert.True(Items.Add(item));
        return item;
    }

    private DailyMenu AddMenu(Guid? itemId = null)
    {
        var menu = new DailyMenu(new Guid("c9b26a54-1d87-43f0-a6e2-5b8d0c7f2a02"),
            new DateOnly(2026, 10, 21), new TimeOnly(10, 0));
        if (itemId is not null)
            menu.AddEntry(new DailyMenuEntry(
                new Guid("e4a63b19-82d7-4c05-bf31-6d9a2e7c3f03"), itemId.Value, 10));
        Assert.True(Menus.Add(menu));
        return menu;
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
