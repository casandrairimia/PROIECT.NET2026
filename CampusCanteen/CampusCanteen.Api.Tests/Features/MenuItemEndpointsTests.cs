using CampusCanteen.Api.Domain.Auth;
using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Features.MenuItems.CreateMenuItem;
using CampusCanteen.Api.Features.MenuItems.GetMenuItemById;
using Microsoft.AspNetCore.Mvc.Testing;
using CampusCanteen.Api.Tests.Infrastructure;
using CampusCanteen.Api.Tests.IntegrationTests;

namespace CampusCanteen.Api.Tests.Features;

public class MenuItemEndpointsTests : IDisposable
{
    private readonly SqliteWebApplicationFactory _factory = new();
    private readonly HttpClient _client;

    public MenuItemEndpointsTests()
    {
        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
        // Menu writes require the canteen admin role.
        IntegrationTestData.AuthenticateAs(_factory, _client, UserRole.CanteenAdmin);
    }

    [Fact]
    public async Task Create_WithValidDetails_PersistsNormalizedItem()
    {
        var response = await _client.PostAsJsonAsync("/api/menu-items/",
            new CreateMenuItemRequest("  Soup  ", "  Vegetable soup  ", 12.345m, ["Carrot"], []));

        Assert.True(response.StatusCode == HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        var created = await response.Content.ReadFromJsonAsync<CreateMenuItemResponse>();
        Assert.NotNull(created);
        Assert.Equal($"/api/menu-items/{created.Id}", response.Headers.Location!.OriginalString);
        var item = await _client.GetFromJsonAsync<GetMenuItemByIdResponse>(response.Headers.Location);
        Assert.NotNull(item);
        Assert.Equal("Soup", item.Title);
        Assert.Equal("Vegetable soup", item.Description);
        Assert.Equal(12.34m, item.Price);
    }

    [Fact]
    public async Task Create_WithInvalidDetails_Returns400WithoutPersistingItem()
    {
        var response = await _client.PostAsJsonAsync("/api/menu-items/",
            new CreateMenuItemRequest("Soup", "Description", 0m, ["Carrot"], []));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Price must be greater than zero.", await response.Content.ReadFromJsonAsync<string>());
        Assert.Empty(await _factory.CreateScopedService<IMenuItemRepository>().GetAllAsync());
    }

    [Fact]
    public async Task Update_WithInvalidDetails_Returns400AndPreservesOriginalState()
    {
        var repository = _factory.CreateScopedService<IMenuItemRepository>();
        var item = MenuItem.Create("Soup", "Original", 12m, ["Carrot"], []).Value!;
        Assert.True((await repository.AddAsync(item)).IsSuccess);

        var response = await _client.PutAsJsonAsync($"/api/menu-items/{item.Id}",
            new { Name = "Changed", Description = "Changed", Price = 0m });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var stored = (await _factory.CreateScopedService<IMenuItemRepository>().GetByIdAsync(item.Id))!;
        Assert.Equal("Soup", stored.Name);
        Assert.Equal("Original", stored.Description);
        Assert.Equal(12m, stored.Price);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
