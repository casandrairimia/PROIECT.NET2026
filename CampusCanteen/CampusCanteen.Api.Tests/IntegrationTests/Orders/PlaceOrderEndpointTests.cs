using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Tests.Fakes;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Tests.IntegrationTests.Orders;

public sealed class PlaceOrderEndpointTests
{
    [Theory]
    [InlineData("/api/orders")]
    [InlineData("/api/v1/orders")]
    public async Task Given_ValidRequest_When_PlacingOrder_Then_PersistsOrderStockAndBooking(string route)
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(IntegrationTestData.OrderNow));
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        var request = new PlaceOrderRequest(seed.StudentId, seed.MenuId, seed.Pickup,
            seed.Pickup.AddMinutes(15), [new(seed.EntryId, 2)]);

        using var response = await client.PostAsJsonAsync(route, request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<PlaceOrderResponse>();
        body.Should().NotBeNull();
        body!.OrderId.Should().NotBeEmpty();
        response.Headers.Location!.OriginalString.Should().Be($"{route}/{body.OrderId}");
        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        var stored = await db.Orders.AsNoTracking().Include(o => o.Lines).Include(o => o.PickupWindow).SingleAsync();
        stored.Id.Should().Be(body.OrderId);
        stored.StudentId.Should().Be(seed.StudentId);
        stored.DailyMenuId.Should().Be(seed.MenuId);
        stored.Status.Should().Be(OrderStatus.Placed);
        stored.TotalPrice.Should().Be(25m);
        stored.PlacedAt.Should().Be(IntegrationTestData.OrderNow);
        stored.Lines.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            DailyMenuEntryId = seed.EntryId, Quantity = 2, UnitPrice = 12.50m, Subtotal = 25m
        });
        stored.PickupWindow.BookedCount.Should().Be(1);
        (await db.DailyMenus.AsNoTracking().Include(m => m.Entries).SingleAsync())
            .Entries.Should().ContainSingle().Which.AvailableStock.Should().Be(3);
    }

    [Theory]
    [InlineData("menu", HttpStatusCode.NotFound, "Meniul nu există.")]
    [InlineData("window", HttpStatusCode.NotFound, "Intervalul de ridicare nu există.")]
    [InlineData("entry", HttpStatusCode.NotFound, "Entry not found in the daily menu.")]
    [InlineData("quantity", HttpStatusCode.BadRequest, "Quantity must be positive.")]
    [InlineData("end", HttpStatusCode.BadRequest, "Ora de final nu corespunde intervalului ales.")]
    [InlineData("student", HttpStatusCode.BadRequest, "Student ID cannot be empty.")]
    [InlineData("empty", HttpStatusCode.BadRequest, "An order must contain at least one non-null line.")]
    [InlineData("nullLines", HttpStatusCode.BadRequest, "Comanda trebuie să conțină cel puțin un preparat.")]
    [InlineData("nullLine", HttpStatusCode.BadRequest, "Lista nu poate conține preparate nule.")]
    [InlineData("duplicate", HttpStatusCode.BadRequest, "Use one line per menu entry and increase its quantity instead.")]
    [InlineData("stock", HttpStatusCode.Conflict, "Insufficient stock.")]
    [InlineData("capacity", HttpStatusCode.Conflict, "The pickup window is full.")]
    [InlineData("unpublished", HttpStatusCode.Conflict, "Cannot reserve portions from an unpublished menu.")]
    public async Task Given_InvalidRequestOrUnavailableResources_When_PlacingOrder_Then_ReturnsExpectedErrorWithoutChanges(
        string scenario, HttpStatusCode expectedStatus, string expectedMessage)
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(IntegrationTestData.OrderNow));
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory,
            stock: scenario == "stock" ? 1 : 5, capacity: 1,
            published: scenario != "unpublished", bookings: scenario == "capacity" ? 1 : 0);
        var valid = new PlaceOrderRequest(seed.StudentId, seed.MenuId, seed.Pickup,
            seed.Pickup.AddMinutes(15), [new(seed.EntryId, 2)]);
        var request = scenario switch
        {
            "menu" => valid with { DailyMenuId = Guid.NewGuid() },
            "window" => valid with { PickupStartsAt = seed.Pickup.AddHours(1) },
            "entry" => valid with { Lines = [new(Guid.NewGuid(), 2)] },
            "quantity" => valid with { Lines = [new(seed.EntryId, 0)] },
            "end" => valid with { PickupEndsAt = seed.Pickup.AddMinutes(30) },
            "student" => valid with { StudentId = Guid.Empty },
            "empty" => valid with { Lines = [] },
            "nullLines" => valid with { Lines = null! },
            "nullLine" => valid with { Lines = [null!] },
            "duplicate" => valid with { Lines = [new(seed.EntryId, 1), new(seed.EntryId, 1)] },
            _ => valid
        };
        var before = await IntegrationTestData.ReadOrderStateAsync(factory);

        using var response = await client.PostAsJsonAsync("/api/orders", request);

        response.StatusCode.Should().Be(expectedStatus);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be(expectedMessage);
        (await IntegrationTestData.ReadOrderStateAsync(factory)).Should().BeEquivalentTo(before);
    }

    [Theory]
    [InlineData(8, 0)]
    [InlineData(8, 1)]
    public async Task Given_TimeAtOrAfterCutoff_When_PlacingOrder_Then_ReturnsConflictWithoutChanges(int hour, int minute)
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(
            new DateTimeOffset(2026, 11, 3, hour, minute, 0, TimeSpan.Zero)));
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        var request = new PlaceOrderRequest(seed.StudentId, seed.MenuId, seed.Pickup,
            seed.Pickup.AddMinutes(15), [new(seed.EntryId, 2)]);
        var before = await IntegrationTestData.ReadOrderStateAsync(factory);

        using var response = await client.PostAsJsonAsync("/api/orders", request);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be(
            "Orders can be placed only on the menu date before 10:00 campus time.");
        (await IntegrationTestData.ReadOrderStateAsync(factory)).Should().BeEquivalentTo(before);
    }
}
