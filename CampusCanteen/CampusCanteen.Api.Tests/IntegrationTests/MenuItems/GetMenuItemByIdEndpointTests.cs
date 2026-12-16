using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Features.MenuItems.GetMenuItemById;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.IntegrationTests.MenuItems;

public class GetMenuItemByIdEndpointTests
{
    [Fact]
    public async Task Given_ExistingItem_When_GettingMenuItemById_Then_ReturnsItemAndKeepsDatabase()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var item = await IntegrationTestData.SeedMenuItemAsync(factory);

        using var response = await client.GetAsync($"/api/menu-items/{item.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetMenuItemByIdResponse>();
        body.Should().NotBeNull();
        body!.Id.Should().Be(item.Id);
        body.Title.Should().Be("Soup");
        body.Description.Should().Be("Vegetable soup");
        body.Price.Should().Be(12.50m);
        body.Ingredients.Should().Equal("Carrot", "Potato");
        body.Allergens.Should().Equal("Celery");
        (await IntegrationTestData.ReadMenuItemsAsync(factory)).Should().ContainSingle()
            .Which.Should().BeEquivalentTo(item);
    }

    [Fact]
    public async Task Given_MissingItem_When_GettingMenuItemById_Then_ReturnsNotFoundAndKeepsDatabase()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var item = await IntegrationTestData.SeedMenuItemAsync(factory);

        using var response = await client.GetAsync($"/api/menu-items/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        await CampusCanteen.Api.Tests.IntegrationTests.IntegrationTestData.AssertProblemDetailsOrEmptyAsync(response);
        (await IntegrationTestData.ReadMenuItemsAsync(factory)).Should().ContainSingle()
            .Which.Should().BeEquivalentTo(item);
    }
}
