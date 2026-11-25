using CampusCanteen.Api.Domain.Auth;
using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Features.KitchenOrders.GetKitchenOrders;
using CampusCanteen.Api.Tests.Fakes;
using CampusCanteen.Api.Tests.Features.KitchenOrders;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.IntegrationTests.KitchenOrders;

public class GetKitchenOrdersEndpointTests
{
    [Theory]
    [InlineData("/api/v1/kitchen/orders")]
    [InlineData("/api/kitchen/orders")]
    public async Task Given_OrderReaderAndStoredMenu_When_Listing_Then_ReturnsPreparationDetailsWithoutChangingStock(string route)
    {
        using var parent = new SqliteWebApplicationFactory();
        var reader = new FakeOrderReadRepository();
        using var factory = KitchenOrderHttpTestData.WithOrders(parent, reader);
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);
        var (item, menu, window) = await KitchenOrderHttpTestData.SeedAsync(factory);
        var order = KitchenOrderTestData.CreateOrder(menu, window, lines: [(menu.Entries[0].Id, 2)]);
        reader.Seed(order);

        using var response = await client.GetAsync(route + KitchenOrderHttpTestData.Query(window.StartsAt));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetKitchenOrdersResponse>();
        body!.PickupWindowId.Should().Be(window.Id);
        var line = body.Orders.Should().ContainSingle().Which.Lines.Should().ContainSingle().Which;
        line.MenuItemId.Should().Be(item.Id);
        line.Name.Should().Be("Soup");
        line.Quantity.Should().Be(2);
        line.Allergens.Should().Equal("Celery");
        (await KitchenOrderHttpTestData.ReadStockAsync(factory, menu.Id)).Should().Be(100);
        reader.Orders.Should().ContainSingle().Which.Should().BeSameAs(order);
    }

    [Fact]
    public async Task Given_EmptyConfiguredWindow_When_Listing_Then_ReturnsEmptyOrders()
    {
        using var parent = new SqliteWebApplicationFactory();
        var reader = new FakeOrderReadRepository();
        using var factory = KitchenOrderHttpTestData.WithOrders(parent, reader);
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);
        var (_, menu, window) = await KitchenOrderHttpTestData.SeedAsync(factory);

        using var response = await client.GetAsync("/api/v1/kitchen/orders" + KitchenOrderHttpTestData.Query(window.StartsAt));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<GetKitchenOrdersResponse>())!.Orders.Should().BeEmpty();
        (await KitchenOrderHttpTestData.ReadStockAsync(factory, menu.Id)).Should().Be(100);
        reader.Orders.Should().BeEmpty();
    }
}
