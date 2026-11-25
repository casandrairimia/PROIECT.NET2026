using CampusCanteen.Api.Domain.Auth;
using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Features.Reports.GetOrderReport;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Tests.IntegrationTests.Reports;

public sealed class GetOrderReportEndpointTests
{
    [Fact]
    public async Task Given_PlacedOrder_When_GettingReport_Then_ReturnsReportAndPreservesDatabase()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory, stock: 5);
        var order = await IntegrationTestData.SeedOrderAsync(factory, seed);
        var from = new DateOnly(2026, 11, 3);
        var to = new DateOnly(2026, 11, 3);
        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        var menuItemId = await db.Set<DailyMenuEntry>()
            .Where(entry => entry.Id == seed.EntryId)
            .Select(entry => entry.MenuItemId)
            .SingleAsync();

        using var response = await client.GetAsync(
            $"/api/v1/reports/orders?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<OrderReportData>();
        body.Should().NotBeNull();
        body!.From.Should().Be(from);
        body.To.Should().Be(to);
        body.TotalOrders.Should().Be(1);
        body.OrdersByStatus["Placed"].Should().Be(1);
        body.OrdersByStatus["Cancelled"].Should().Be(0);
        body.OrdersByStatus["PickedUp"].Should().Be(0);
        body.OrdersByStatus["NoShow"].Should().Be(0);
        body.TotalValue.Should().Be(25m);
        body.PortionsByMenuItem.Should().ContainSingle()
            .Which.Should().Be(new OrderReportItemData(menuItemId, "Soup", 2));
        body.MostOrderedItems.Should().ContainSingle()
            .Which.Should().Be(new OrderReportItemData(menuItemId, "Soup", 2));
        
        var savedOrder = await db.Orders
            .AsNoTracking()
            .Include(saved => saved.Lines)
            .SingleAsync(saved => saved.Id == order.Id);
        savedOrder.Status.Should().Be(OrderStatus.Placed);
        savedOrder.Lines.Should().ContainSingle()
            .Which.Quantity.Should().Be(2);

        var menu = await db.DailyMenus
            .AsNoTracking()
            .Include(saved => saved.Entries)
            .SingleAsync(saved => saved.Id == seed.MenuId);
        menu.Entries.Single().AvailableStock.Should().Be(3);
    }
    
    [Fact]
    public async Task Given_FromDateAfterToDate_When_GettingReport_Then_ReturnsBadRequestWithoutChangingDatabase()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
        var before = await IntegrationTestData.ReadOrderStateAsync(factory);

        using var response = await client.GetAsync(
            "/api/v1/reports/orders?from=2026-11-04&to=2026-11-03");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be(
            "The report period is invalid.");

        var after = await IntegrationTestData.ReadOrderStateAsync(factory);
        after.Should().BeEquivalentTo(before);
    }
    
    [Fact]
    public async Task Given_PlacedAndCancelledOrders_When_GettingReport_Then_ExcludesCancelledValueAndPortions()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory, stock: 20);
        await IntegrationTestData.SeedOrderAsync(factory, seed);
        await IntegrationTestData.SeedOrderAsync(
            factory, seed, status: OrderStatus.Cancelled);

        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        var menuItemId = await db.Set<DailyMenuEntry>()
            .Where(entry => entry.Id == seed.EntryId)
            .Select(entry => entry.MenuItemId)
            .SingleAsync();

        using var response = await client.GetAsync(
            "/api/v1/reports/orders?from=2026-11-03&to=2026-11-03");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<OrderReportData>();
        body.Should().NotBeNull();
        body!.TotalOrders.Should().Be(2);
        body.OrdersByStatus["Placed"].Should().Be(1);
        body.OrdersByStatus["Cancelled"].Should().Be(1);
        body.TotalValue.Should().Be(25m);
        body.PortionsByMenuItem.Should().ContainSingle()
            .Which.Should().Be(new OrderReportItemData(menuItemId, "Soup", 2));

        var savedOrders = await db.Orders.AsNoTracking().ToListAsync();
        savedOrders.Select(order => order.Status)
            .Should().BeEquivalentTo(new[]
            {
                OrderStatus.Placed,
                OrderStatus.Cancelled
            });
        var menu = await db.DailyMenus.AsNoTracking()
            .Include(saved => saved.Entries)
            .SingleAsync(saved => saved.Id == seed.MenuId);
        menu.Entries.Single().AvailableStock.Should().Be(18);
    }
    
    [Fact]
    public async Task Given_NoOrdersInPeriod_When_GettingReport_Then_ReturnsZeroTotalsWithoutChangingDatabase()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
        var before = await IntegrationTestData.ReadOrderStateAsync(factory);

        using var response = await client.GetAsync(
            "/api/v1/reports/orders?from=2026-11-03&to=2026-11-03");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<OrderReportData>();
        body.Should().NotBeNull();
        body!.TotalOrders.Should().Be(0);
        body.OrdersByStatus["Placed"].Should().Be(0);
        body.OrdersByStatus["Cancelled"].Should().Be(0);
        body.OrdersByStatus["PickedUp"].Should().Be(0);
        body.OrdersByStatus["NoShow"].Should().Be(0);
        body.TotalValue.Should().Be(0m);
        body.PortionsByMenuItem.Should().BeEmpty();
        body.MostOrderedItems.Should().BeEmpty();

        var after = await IntegrationTestData.ReadOrderStateAsync(factory);
        after.Should().BeEquivalentTo(before);
    }
}