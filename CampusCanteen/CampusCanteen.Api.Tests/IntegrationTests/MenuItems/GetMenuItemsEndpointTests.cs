using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Features.MenuItems.GetMenuItems;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.IntegrationTests.MenuItems;

public class GetMenuItemsEndpointTests
{
    [Fact]
    public async Task Given_NoItems_When_GettingMenuItems_Then_ReturnsEmptyListAndKeepsDatabaseEmpty()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/menu-items");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).Should().Be("[]");
        (await IntegrationTestData.ReadMenuItemsAsync(factory)).Should().BeEmpty();
    }

    [Fact]
    public async Task Given_SeveralItems_When_GettingMenuItems_Then_ReturnsSummariesOrderedByNameAndKeepsDatabase()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var soup = await IntegrationTestData.SeedMenuItemAsync(factory, "Soup", 12.50m);
        var pie = await IntegrationTestData.SeedMenuItemAsync(factory, "apple pie", 8m);

        using var response = await client.GetAsync("/api/menu-items");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<List<GetMenuItemsResponse>>()).Should().Equal(
            new GetMenuItemsResponse(pie.Id, "apple pie", "Vegetable soup", 8m),
            new GetMenuItemsResponse(soup.Id, "Soup", "Vegetable soup", 12.50m));
        (await IntegrationTestData.ReadMenuItemsAsync(factory)).Should().BeEquivalentTo([soup, pie]);
    }
}
