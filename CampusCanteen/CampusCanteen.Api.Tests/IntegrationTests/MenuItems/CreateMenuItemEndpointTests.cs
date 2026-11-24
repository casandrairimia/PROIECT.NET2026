using CampusCanteen.Api.Domain.Auth;
using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Features.MenuItems.CreateMenuItem;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.IntegrationTests.MenuItems;

public class CreateMenuItemEndpointTests
{
    [Fact]
    public async Task Given_ValidRequest_When_CreatingMenuItem_Then_ReturnsCreatedAndPersistsNormalizedItem()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
        var request = new CreateMenuItemRequest(
            "  Soup  ", "  Vegetable soup  ", 12.345m, ["Carrot", "Potato"], ["Celery"]);

        using var response = await client.PostAsJsonAsync("/api/menu-items", request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<CreateMenuItemResponse>();
        body.Should().NotBeNull();
        body!.Id.Should().NotBe(Guid.Empty);
        response.Headers.Location!.OriginalString.Should().Be($"/api/menu-items/{body.Id}");
        var stored = (await IntegrationTestData.ReadMenuItemsAsync(factory)).Should().ContainSingle().Subject;
        stored.Id.Should().Be(body.Id);
        stored.Title.Should().Be("Soup");
        stored.Description.Should().Be("Vegetable soup");
        stored.Price.Should().Be(12.34m);
        stored.Ingredients.Should().Equal("Carrot", "Potato");
        stored.Allergens.Should().Equal("Celery");
    }

    [Fact]
    public async Task Given_BlankTitle_When_CreatingMenuItem_Then_ReturnsBadRequestAndStoresNothing()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
        var request = new CreateMenuItemRequest("   ", "Vegetable soup", 12m, ["Carrot"], []);

        using var response = await client.PostAsJsonAsync("/api/menu-items", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be("Items must have a name");
        (await IntegrationTestData.ReadMenuItemsAsync(factory)).Should().BeEmpty();
    }
}
