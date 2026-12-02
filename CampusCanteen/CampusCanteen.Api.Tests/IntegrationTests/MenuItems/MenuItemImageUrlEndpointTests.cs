using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Features.MenuItems.CreateMenuItem;
using CampusCanteen.Api.Features.MenuItems.GetMenuItemById;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Tests.IntegrationTests.MenuItems;

public sealed class MenuItemImageUrlEndpointTests
{
    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("//images.example.test/dish.jpg")]
    [InlineData("ftp://images.example.test/dish.jpg")]
    public async Task Given_InvalidImageUrl_When_CreatingMenuItem_Then_RejectsAndDoesNotSave(string imageUrl)
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, CampusCanteen.Api.Domain.Auth.UserRole.CanteenAdmin);
        var request = new CreateMenuItemRequest("Soup", "Warm soup", 5m, ["Carrot"], [], imageUrl);

        using var response = await client.PostAsJsonAsync("/api/v1/menu-items", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await factory.CreateScopedService<CampusCanteenDbContext>().MenuItems.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Given_ValidImageUrl_When_CreatingMenuItem_Then_PersistsAndReturnsItOnDetail()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, CampusCanteen.Api.Domain.Auth.UserRole.CanteenAdmin);
        const string imageUrl = "https://images.example.test/soup.jpg";
        var request = new CreateMenuItemRequest("Soup", "Warm soup", 5m, ["Carrot"], [], imageUrl);

        using var created = await client.PostAsJsonAsync("/api/v1/menu-items", request);
        var body = (await created.Content.ReadFromJsonAsync<CreateMenuItemResponse>())!;
        using var detail = await client.GetAsync($"/api/v1/menu-items/{body.Id}");

        created.StatusCode.Should().Be(HttpStatusCode.Created);
        detail.StatusCode.Should().Be(HttpStatusCode.OK);
        (await detail.Content.ReadFromJsonAsync<GetMenuItemByIdResponse>())!.ImageUrl.Should().Be(imageUrl);
    }
}
