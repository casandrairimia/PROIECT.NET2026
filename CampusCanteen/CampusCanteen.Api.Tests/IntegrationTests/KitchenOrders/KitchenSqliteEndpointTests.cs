using CampusCanteen.Api.Domain.Auth;
using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Features.KitchenOrders.GetKitchenOrders;
using CampusCanteen.Api.Features.KitchenOrders.GetKitchenPortionsSummary;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Tests.Fakes;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Tests.IntegrationTests.KitchenOrders;

public class KitchenSqliteEndpointTests
{
    private static readonly DateTimeOffset End = IntegrationTestData.OrderNow.AddHours(3).AddMinutes(15);

    [Theory]
    [InlineData("/api/v1/kitchen/orders")]
    [InlineData("/api/kitchen/orders")]
    public async Task Given_OrdersInDifferentWindows_When_Listing_Then_ReturnsPreparationDetailsAndKeepsDatabase(string route)
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory, stock: 20);
        var order = await IntegrationTestData.SeedOrderAsync(factory, seed);
        var cancelled = await IntegrationTestData.SeedOrderAsync(factory, seed, status: OrderStatus.Cancelled);
        var otherPickup = seed.Pickup.AddMinutes(15);
        await IntegrationTestData.SeedPickupWindowAsync(factory, otherPickup, capacity: 5);
        var other = seed with { Pickup = otherPickup };
        await IntegrationTestData.SeedOrderAsync(factory, other);
        var before = await IntegrationTestData.ReadOrderStateAsync(factory);

        using var response = await client.GetAsync(route + KitchenOrderHttpTestData.Query(seed.Pickup));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetKitchenOrdersResponse>();
        body!.Orders.Select(value => value.Id).Should().BeEquivalentTo([order.Id, cancelled.Id]);
        body.Orders.Single(value => value.Id == order.Id).Lines.Should().ContainSingle()
            .Which.Should().BeEquivalentTo(new { Quantity = 2, Name = "Soup", Ingredients = new[] { "Carrot", "Potato" }, Allergens = new[] { "Celery" } });
        (await IntegrationTestData.ReadOrderStateAsync(factory)).Should().BeEquivalentTo(before);
    }

    [Theory]
    [InlineData("/api/v1/kitchen/orders/summary")]
    [InlineData("/api/kitchen/orders/summary")]
    public async Task Given_PlacedAndCancelledOrders_When_Summarizing_Then_CountsOnlyPreparationPortions(string route)
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory, stock: 20);
        await IntegrationTestData.SeedOrderAsync(factory, seed);
        await IntegrationTestData.SeedOrderAsync(factory, seed);
        await IntegrationTestData.SeedOrderAsync(factory, seed, status: OrderStatus.Cancelled);
        var before = await IntegrationTestData.ReadOrderStateAsync(factory);

        using var response = await client.GetAsync(route + KitchenOrderHttpTestData.Query(seed.Pickup));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetKitchenPortionsSummaryResponse>();
        body!.Items.Should().ContainSingle().Which.Should().BeEquivalentTo(new { Name = "Soup", Portions = 4L });
        (await IntegrationTestData.ReadOrderStateAsync(factory)).Should().BeEquivalentTo(before);
    }

    [Theory]
    [InlineData("/api/v1/kitchen/orders", "picked-up", OrderStatus.PickedUp)]
    [InlineData("/api/kitchen/orders", "picked-up", OrderStatus.PickedUp)]
    [InlineData("/api/v1/kitchen/orders", "no-show", OrderStatus.NoShow)]
    [InlineData("/api/kitchen/orders", "no-show", OrderStatus.NoShow)]
    public async Task Given_StoredOrder_When_Marking_Then_PersistsStatusWithoutReleasingReservations(
        string route, string action, OrderStatus expected)
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(End));
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        var order = await IntegrationTestData.SeedOrderAsync(factory, seed);

        using var response = await client.PatchAsync($"{route}/{order.Id}/{action}", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await CampusCanteen.Api.Tests.IntegrationTests.IntegrationTestData.AssertProblemDetailsOrEmptyAsync(response);
        var stored = await ReadOrderAsync(factory, order.Id);
        stored.Status.Should().Be(expected);
        stored.Version.Should().Be(1);
        stored.TotalPrice.Should().Be(25m);
        stored.Lines.Should().BeEquivalentTo(order.Lines);
        stored.PickupWindow.BookedCount.Should().Be(1);
        (await IntegrationTestData.ReadDailyMenusAsync(factory)).Single().Entries.Single().AvailableStock.Should().Be(3);
    }

    [Theory]
    [InlineData("picked-up", OrderStatus.Cancelled)]
    [InlineData("picked-up", OrderStatus.PickedUp)]
    [InlineData("picked-up", OrderStatus.NoShow)]
    [InlineData("no-show", OrderStatus.Cancelled)]
    [InlineData("no-show", OrderStatus.PickedUp)]
    [InlineData("no-show", OrderStatus.NoShow)]
    public async Task Given_FinalStatus_When_Marking_Then_ReturnsConflictAndPreservesDatabase(string action, OrderStatus status)
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(End));
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        var order = await IntegrationTestData.SeedOrderAsync(factory, seed);
        await SetStatusAsync(factory, order.Id, status);
        var before = await IntegrationTestData.ReadOrderStateAsync(factory);

        using var response = await client.PatchAsync($"/api/v1/kitchen/orders/{order.Id}/{action}", null);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be("Only a placed order can change status.");
        (await IntegrationTestData.ReadOrderStateAsync(factory)).Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task Given_OneTickBeforeEnd_When_MarkingNoShow_Then_RefusesAndPreservesDatabase()
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(End.AddTicks(-1)));
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        var order = await IntegrationTestData.SeedOrderAsync(factory, seed);
        var before = await IntegrationTestData.ReadOrderStateAsync(factory);

        using var response = await client.PatchAsync($"/api/v1/kitchen/orders/{order.Id}/no-show", null);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.Content.ReadFromJsonAsync<string>()).Should()
            .Be("An order can be marked as no-show only after its pickup window ends.");
        (await IntegrationTestData.ReadOrderStateAsync(factory)).Should().BeEquivalentTo(before);
    }

    private static Task<Order> ReadOrderAsync(SqliteWebApplicationFactory factory, Guid id) =>
        factory.CreateScopedService<CampusCanteenDbContext>().Orders.AsNoTracking()
            .Include(value => value.Lines).Include(value => value.PickupWindow).SingleAsync(value => value.Id == id);

    private static async Task SetStatusAsync(SqliteWebApplicationFactory factory, Guid id, OrderStatus status)
    {
        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        var order = await db.Orders.Include(value => value.Lines).Include(value => value.PickupWindow).SingleAsync(value => value.Id == id);
        _ = status switch
        {
            OrderStatus.Cancelled => order.Cancel(new ManualTimeProvider(IntegrationTestData.OrderNow)).Value,
            OrderStatus.PickedUp => order.MarkPickedUp().Value,
            OrderStatus.NoShow => order.MarkNoShow(new ManualTimeProvider(End)).Value,
            _ => throw new InvalidOperationException("A final status is required.")
        };
        await db.SaveChangesAsync();
    }
}
