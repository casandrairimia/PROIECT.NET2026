using CampusCanteen.Api.Domain.Auth;
using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Features.KitchenOrders.GetKitchenPortionsSummary;
using CampusCanteen.Api.Tests.Fakes;
using CampusCanteen.Api.Tests.Features.KitchenOrders;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.IntegrationTests.KitchenOrders;

public class GetKitchenPortionsSummaryEndpointTests
{
    [Theory]
    [InlineData("/api/v1/kitchen/orders/summary")]
    [InlineData("/api/kitchen/orders/summary")]
    public async Task Given_ActiveAndCancelledOrders_When_Summarizing_Then_ReturnsOnlyNonCancelledPortions(string route)
    {
        using var parent = new SqliteWebApplicationFactory();
        var reader = new FakeOrderReadRepository();
        using var factory = KitchenOrderHttpTestData.WithOrders(parent, reader);
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);
        var (item, menu, window) = await KitchenOrderHttpTestData.SeedAsync(factory);
        var active = KitchenOrderTestData.CreateOrder(menu, window, lines: [(menu.Entries[0].Id, 2)]);
        var cancelled = KitchenOrderTestData.CreateOrder(menu, window, OrderStatus.Cancelled,
            lines: [(menu.Entries[0].Id, 50)]);
        reader.Seed(active, cancelled);

        using var response = await client.GetAsync(route + KitchenOrderHttpTestData.Query(window.StartsAt));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetKitchenPortionsSummaryResponse>();
        body!.PickupWindowId.Should().Be(window.Id);
        body.Items.Should().ContainSingle().Which.Should().Be(new KitchenPortionsResponse(item.Id, "Soup", 2));
        (await KitchenOrderHttpTestData.ReadStockAsync(factory, menu.Id)).Should().Be(100);
        reader.Orders.Select(order => order.Status).Should().Equal(OrderStatus.Placed, OrderStatus.Cancelled);
    }
}
