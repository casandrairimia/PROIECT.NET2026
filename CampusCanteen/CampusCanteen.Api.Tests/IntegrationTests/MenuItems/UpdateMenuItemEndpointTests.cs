using CampusCanteen.Api.Domain.Auth;
using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.IntegrationTests.MenuItems;

public class UpdateMenuItemEndpointTests
{
    [Fact]
    public async Task Given_ExistingItemAndValidRequest_When_UpdatingMenuItem_Then_ReturnsOkAndPersistsChanges()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
        var item = await IntegrationTestData.SeedMenuItemAsync(factory);
        var request = new UpdateMenuItemRequest("  Tomato soup  ", "Fresh", 14.999m);

        using var response = await client.PutAsJsonAsync($"/api/menu-items/{item.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<UpdateMenuItemResponse>())
            .Should().Be(new UpdateMenuItemResponse(item.Id, "Tomato soup", "Fresh", 15.00m));
        var stored = (await IntegrationTestData.ReadMenuItemsAsync(factory)).Should().ContainSingle().Subject;
        stored.Title.Should().Be("Tomato soup");
        stored.Description.Should().Be("Fresh");
        stored.Price.Should().Be(15.00m);
        stored.Ingredients.Should().Equal("Carrot", "Potato");
        stored.Allergens.Should().Equal("Celery");
    }

    [Fact]
    public async Task Given_InvalidPrice_When_UpdatingMenuItem_Then_ReturnsBadRequestAndKeepsItem()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
        var item = await IntegrationTestData.SeedMenuItemAsync(factory);
        var request = new UpdateMenuItemRequest("Tomato soup", "Fresh", 0m);

        using var response = await client.PutAsJsonAsync($"/api/menu-items/{item.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be("Price must be greater than zero.");
        (await IntegrationTestData.ReadMenuItemsAsync(factory)).Should().ContainSingle()
            .Which.Should().BeEquivalentTo(item);
    }

    [Fact]
    public async Task Given_MissingItem_When_UpdatingMenuItem_Then_ReturnsNotFoundAndKeepsOtherItems()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
        var item = await IntegrationTestData.SeedMenuItemAsync(factory);
        var request = new UpdateMenuItemRequest("Tomato soup", "Fresh", 14m);

        using var response = await client.PutAsJsonAsync($"/api/menu-items/{Guid.NewGuid()}", request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        await CampusCanteen.Api.Tests.IntegrationTests.IntegrationTestData.AssertProblemDetailsOrEmptyAsync(response);
        (await IntegrationTestData.ReadMenuItemsAsync(factory)).Should().ContainSingle()
            .Which.Should().BeEquivalentTo(item);
    }
}
