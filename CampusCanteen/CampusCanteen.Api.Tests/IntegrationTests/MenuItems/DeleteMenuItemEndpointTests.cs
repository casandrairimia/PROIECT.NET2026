using CampusCanteen.Api.Domain.Auth;
using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Features.MenuItems.DeleteMenuItem;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.IntegrationTests.MenuItems;

public class DeleteMenuItemEndpointTests
{
    [Fact]
    public async Task Given_UnreferencedItem_When_DeletingMenuItem_Then_ReturnsNoContentAndRemovesItem()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
        var item = await IntegrationTestData.SeedMenuItemAsync(factory);

        using var response = await client.DeleteAsync($"/api/menu-items/{item.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await CampusCanteen.Api.Tests.IntegrationTests.IntegrationTestData.AssertProblemDetailsOrEmptyAsync(response);
        (await IntegrationTestData.ReadMenuItemsAsync(factory)).Should().BeEmpty();
    }

    [Fact]
    public async Task Given_MissingItem_When_DeletingMenuItem_Then_ReturnsNotFoundAndKeepsOtherItems()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
        var item = await IntegrationTestData.SeedMenuItemAsync(factory);

        using var response = await client.DeleteAsync($"/api/menu-items/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.Content.ReadFromJsonAsync<DeleteMenuItemResponse>())
            .Should().Be(new DeleteMenuItemResponse("Menu item not found."));
        (await IntegrationTestData.ReadMenuItemsAsync(factory)).Should().ContainSingle()
            .Which.Should().BeEquivalentTo(item);
    }

    [Fact]
    public async Task Given_ItemReferencedByDailyMenu_When_DeletingMenuItem_Then_ReturnsConflictAndKeepsBothResources()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
        var item = await IntegrationTestData.SeedMenuItemAsync(factory);
        var menu = await IntegrationTestData.SeedDailyMenuAsync(factory, new DateOnly(2026, 10, 29), (item.Id, 20));

        using var response = await client.DeleteAsync($"/api/menu-items/{item.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.Content.ReadFromJsonAsync<DeleteMenuItemResponse>()).Should().Be(new DeleteMenuItemResponse(
            "Cannot delete a menu item referenced by a daily menu. Remove its menu entries first."));
        (await IntegrationTestData.ReadMenuItemsAsync(factory)).Should().ContainSingle()
            .Which.Should().BeEquivalentTo(item);
        (await IntegrationTestData.ReadDailyMenusAsync(factory)).Should().ContainSingle()
            .Which.Should().BeEquivalentTo(menu);
    }
}
