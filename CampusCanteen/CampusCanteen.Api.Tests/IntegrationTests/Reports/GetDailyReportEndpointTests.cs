using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Features.Reports.GetDailyReport;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Tests.IntegrationTests.Reports;

public sealed class GetDailyReportEndpointTests
{
    private const string DayUrl =
        "/api/v1/reports/daily" +
        "?from=2026-11-03&to=2026-11-03";

    // TEST 1:
    // Two orders for the same dish should
    // have their quantities combined.

    [Fact]
    public async Task
        Given_TwoOrdersForSameDish_When_GettingDailyReport_Then_CombinesQuantities()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);

        var seed = await IntegrationTestData
            .SeedOrderingDataAsync(
                factory,
                stock: 10);

        await IntegrationTestData.SeedOrderAsync(
            factory,
            seed);

        await IntegrationTestData.SeedOrderAsync(
            factory,
            seed);

        var db = factory
            .CreateScopedService<CampusCanteenDbContext>();

        var itemId = await db.Set<DailyMenuEntry>()
            .Where(entry => entry.Id == seed.EntryId)
            .Select(entry => entry.MenuItemId)
            .SingleAsync();

        var before = await IntegrationTestData
            .ReadOrderStateAsync(factory);

        using var response = await client.GetAsync(DayUrl);

        response.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        var body = await response.Content
            .ReadFromJsonAsync<GetDailyReportResponse>();

        body.Should().NotBeNull();

        body!.Items.Should()
            .ContainSingle()
            .Which.Should().Be(
                new DailyDemandDto(
                    new DateOnly(2026, 11, 3),
                    itemId,
                    "Soup",
                    4,
                    false));

        // Verify that reporting did not change
        // existing orders, menus, or pickup windows.

        (await IntegrationTestData
            .ReadOrderStateAsync(factory))
            .Should().BeEquivalentTo(before);
    }

    // TEST 2:
    // Cancelled orders must not contribute
    // to the number of sold portions.

    [Fact]
    public async Task
        Given_CancelledOrder_When_GettingDailyReport_Then_IgnoresCancelledQuantities()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);

        var seed = await IntegrationTestData
            .SeedOrderingDataAsync(
                factory,
                stock: 10);

        await IntegrationTestData.SeedOrderAsync(
            factory,
            seed);

        await IntegrationTestData.SeedOrderAsync(
            factory,
            seed,
            status: OrderStatus.Cancelled);

        using var response = await client.GetAsync(DayUrl);

        response.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        var body = await response.Content
            .ReadFromJsonAsync<GetDailyReportResponse>();

        body.Should().NotBeNull();

        body!.Items.Should()
            .ContainSingle()
            .Which.PortionsSold.Should().Be(2);
    }

    // TEST 3:
    // A published dish with no orders
    // should report zero portions.

    [Fact]
    public async Task
        Given_PublishedMenuWithNoOrders_When_GettingDailyReport_Then_ReportsZero()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);

        await IntegrationTestData.SeedOrderingDataAsync(
            factory,
            stock: 10);

        using var response = await client.GetAsync(DayUrl);

        response.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        var body = await response.Content
            .ReadFromJsonAsync<GetDailyReportResponse>();

        body.Should().NotBeNull();

        body!.Items.Should()
            .ContainSingle()
            .Which.PortionsSold.Should().Be(0);
    }

    // TEST 4:
    // An unpublished menu does not represent
    // a valid historical demand observation.

    [Fact]
    public async Task
        Given_UnpublishedMenu_When_GettingDailyReport_Then_DoesNotReportZeroDemand()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);

        await IntegrationTestData.SeedOrderingDataAsync(
            factory,
            published: false);

        using var response = await client.GetAsync(DayUrl);

        response.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        var body = await response.Content
            .ReadFromJsonAsync<GetDailyReportResponse>();

        body.Should().NotBeNull();
        body!.Items.Should().BeEmpty();
    }

    // TEST 5:
    // Filtering by MenuItemId should only
    // return observations for that dish.

    [Fact]
    public async Task
        Given_MenuItemFilter_When_GettingDailyReport_Then_ReturnsOnlyThatDish()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);

        var soup = await IntegrationTestData
            .SeedMenuItemAsync(factory, "Soup");

        var pasta = await IntegrationTestData
            .SeedMenuItemAsync(factory, "Pasta");

        var menu = await IntegrationTestData
            .SeedDailyMenuAsync(
                factory,
                new DateOnly(2026, 11, 3),
                (soup.Id, 10),
                (pasta.Id, 10));

        var db = factory
            .CreateScopedService<CampusCanteenDbContext>();

        var trackedMenu = await db.DailyMenus
            .Include(m => m.Entries)
            .SingleAsync(m => m.Id == menu.Id);

        trackedMenu.Publish().IsSuccess
            .Should().BeTrue();

        await db.SaveChangesAsync();

        using var response = await client.GetAsync(
            DayUrl + $"&menuItemId={pasta.Id}");

        response.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        var body = await response.Content
            .ReadFromJsonAsync<GetDailyReportResponse>();

        body.Should().NotBeNull();

        body!.Items.Should()
            .ContainSingle()
            .Which.Should().Be(
                new DailyDemandDto(
                    new DateOnly(2026, 11, 3),
                    pasta.Id,
                    "Pasta",
                    0,
                    false));
    }

    // TEST 6:
    // Invalid date ranges should be rejected.

    [Fact]
    public async Task
        Given_InvalidDateRange_When_GettingDailyReport_Then_ReturnsBadRequest()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);

        using var response = await client.GetAsync(
            "/api/v1/reports/daily" +
            "?from=2026-11-04&to=2026-11-03");

        response.StatusCode.Should()
            .Be(HttpStatusCode.BadRequest);

        (await response.Content.ReadFromJsonAsync<string>())
            .Should().Be(
                "The report period is invalid.");
    }

    // TEST 7:
    // With no published menus, no dish-date
    // observations should be returned.

    [Fact]
    public async Task
        Given_NoPublishedMenus_When_GettingDailyReport_Then_ReturnsEmptyItems()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);

        using var response = await client.GetAsync(DayUrl);

        response.StatusCode.Should()
            .Be(HttpStatusCode.OK);

        var body = await response.Content
            .ReadFromJsonAsync<GetDailyReportResponse>();

        body.Should().NotBeNull();

        body!.Items.Should().BeEmpty();
    }
}