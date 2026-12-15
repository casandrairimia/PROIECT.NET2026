using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Infrastructure.Repositories;
using CampusCanteen.Api.Tests.Fakes;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Tests.Infrastructure;

public sealed class OrderPlacementTests : IDisposable
{
    private readonly SqliteTestDatabase _database = new();
    private static readonly DateOnly Day = new(2026, 11, 2);
    private static readonly DateTimeOffset Pickup = new(2026, 11, 2, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = Pickup.AddHours(-3);
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Bucharest");

    [Fact]
    public async Task ValidPlacementPersistsOrderLinesStockAndBooking()
    {
        var seed = await SeedAsync();
        await using var db = _database.CreateContext();
        var result = await Handler(db).HandleAsync(Command(seed));

        Assert.True(result.IsSuccess);
        await using var read = _database.CreateContext();
        var order = await read.Orders.Include(o => o.Lines).Include(o => o.PickupWindow).SingleAsync();
        Assert.Equal(result.Value.OrderId, order.Id);
        Assert.Equal(OrderStatus.Placed, order.Status);
        Assert.Equal(25m, order.TotalPrice);
        Assert.Equal(12.5m, Assert.Single(order.Lines).UnitPrice);
        Assert.Equal(2, Assert.Single(order.Lines).Quantity);
        Assert.Equal(3, (await read.Set<DailyMenuEntry>().SingleAsync(e => e.Id == seed.EntryId)).AvailableStock);
        Assert.Equal(1, order.PickupWindow.BookedCount);
        Assert.Equal(Now, order.PlacedAt);
        Assert.Equal(new DateTimeOffset(2026, 11, 2, 8, 0, 0, TimeSpan.Zero), order.CancellationDeadline);
    }

    [Theory]
    [InlineData("quantity", "OrderLine.InvalidQuantity")]
    [InlineData("empty", "Order.InvalidLines")]
    [InlineData("duplicate", "Order.DuplicateEntries")]
    [InlineData("student", "Order.EmptyStudentId")]
    [InlineData("entry", "DailyMenu.EntryNotFound")]
    [InlineData("menu", "Order.MenuNotFound")]
    [InlineData("window", "Order.PickupWindowNotFound")]
    [InlineData("end", "Order.PickupWindowMismatch")]
    [InlineData("nullLines", "Order.EmptyLines")]
    [InlineData("nullLine", "Order.NullLine")]
    [InlineData("cutoff", "Order.OrderingClosed")]
    public async Task InvalidPlacementDoesNotPersistChanges(string scenario, string code)
    {
        var seed = await SeedAsync();
        var command = Command(seed);
        command = scenario switch
        {
            "quantity" => command with { Lines = [new(seed.EntryId, 0)] },
            "empty" => command with { Lines = [] },
            "duplicate" => command with { Lines = [new(seed.EntryId, 1), new(seed.EntryId, 1)] },
            "student" => command with { StudentId = Guid.Empty },
            "entry" => command with { Lines = [new(Guid.NewGuid(), 1)] },
            "menu" => command with { DailyMenuId = Guid.NewGuid() },
            "window" => command with { PickupStartsAt = Pickup.AddHours(1) },
            "end" => command with { PickupEndsAt = Pickup.AddMinutes(30) },
            "nullLines" => command with { Lines = null! },
            "nullLine" => command with { Lines = [null!] },
            _ => command
        };
        await using var db = _database.CreateContext();
        var result = await Handler(db, scenario == "cutoff" ? Pickup.AddHours(-2) : Now)
            .HandleAsync(command);

        Assert.True(result.IsFailure);
        Assert.Equal(code, result.Error.Code);
        await db.SaveChangesAsync();
        await AssertUnchangedAsync(seed);
    }

    [Theory]
    [InlineData("stock", "DailyMenuEntry.InsufficientStock")]
    [InlineData("capacity", "PickupWindow.Full")]
    [InlineData("unpublished", "DailyMenu.Unpublished")]
    public async Task ReservationFailureDiscardsEarlierReservations(string scenario, string code)
    {
        var seed = await SeedAsync(published: scenario != "unpublished", full: scenario == "capacity");
        var command = Command(seed);
        if (scenario == "stock")
            command = command with { Lines = [new(seed.EntryId, 2), new(seed.SecondEntryId, 1)] };

        await using var db = _database.CreateContext();
        var result = await Handler(db).HandleAsync(command);
        Assert.True(result.IsFailure);
        Assert.Equal(code, result.Error.Code);
        Assert.Empty(db.ChangeTracker.Entries());
        await db.SaveChangesAsync();
        await AssertUnchangedAsync(seed, scenario == "capacity" ? 1 : 0);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task StaleStockOrWindowRollsBackEntireSecondPlacement(bool conflictOnStock)
    {
        var first = await SeedAsync(secondInitialStock: conflictOnStock ? 0 : 5);
        var second = conflictOnStock ? first : first with { EntryId = first.SecondEntryId };
        await using var firstDb = _database.CreateContext();
        await using var secondDb = _database.CreateContext();
        // Isolate conflicts: shared stock with different windows, or different menus with a shared window.
        var firstState = await LoadAndReserveAsync(firstDb, first.MenuId, first.PickupStartsAt, first.EntryId);
        var otherStart = conflictOnStock ? Pickup.AddMinutes(15) : first.PickupStartsAt;
        if (conflictOnStock)
        {
            await using var setup = _database.CreateContext();
            await new EfPickupWindowRepository(setup).AddAsync(
                PickupWindow.Create(otherStart, otherStart.AddMinutes(15), 5).Value);
        }
        var secondState = await LoadAndReserveAsync(secondDb, second.MenuId, otherStart, second.EntryId);

        Assert.True((await new EfOrderRepository(firstDb).SaveAsync(
            firstState.Order, firstState.Menu, firstState.Window)).IsSuccess);
        var failed = await new EfOrderRepository(secondDb).SaveAsync(
            secondState.Order, secondState.Menu, secondState.Window);

        Assert.True(failed.IsFailure);
        Assert.Equal("Order.ConcurrencyConflict", failed.Error.Code);
        Assert.Empty(secondDb.ChangeTracker.Entries());
        await using var read = _database.CreateContext();
        Assert.Equal(1, await read.Orders.CountAsync());
        Assert.Equal(1, await read.Set<OrderLine>().CountAsync());
        var secondStock = await read.Set<DailyMenuEntry>().SingleAsync(e => e.Id == second.EntryId);
        Assert.Equal(conflictOnStock ? 4 : 5, secondStock.AvailableStock);
        var secondWindow = await new EfPickupWindowRepository(read).GetByStartAsync(otherStart);
        Assert.Equal(conflictOnStock ? 0 : 1, secondWindow!.BookedCount);
    }

    [Fact]
    public async Task Given_TwoContextsReserveLastPortion_When_SavingBothOrders_Then_OnlyOneReservationAndOrderPersist()
    {
        var seed = await SeedAsync(initialStock: 1);
        var secondPickup = Pickup.AddMinutes(15);
        await using (var setup = _database.CreateContext())
        {
            var secondWindow = PickupWindow.Create(
                secondPickup,
                secondPickup.AddMinutes(15),
                capacity: 1).Value;
            Assert.True((await new EfPickupWindowRepository(setup).AddAsync(secondWindow)).IsSuccess);
        }

        await using var firstDb = _database.CreateContext();
        await using var secondDb = _database.CreateContext();
        var firstState = await LoadAndReserveAsync(firstDb, seed.MenuId, Pickup);
        var secondState = await LoadAndReserveAsync(secondDb, seed.MenuId, secondPickup);

        var firstSave = await new EfOrderRepository(firstDb).SaveAsync(
            firstState.Order, firstState.Menu, firstState.Window);
        var secondSave = await new EfOrderRepository(secondDb).SaveAsync(
            secondState.Order, secondState.Menu, secondState.Window);

        Assert.True(firstSave.IsSuccess);
        Assert.True(secondSave.IsFailure);
        Assert.Equal("Order.ConcurrencyConflict", secondSave.Error.Code);
        Assert.Empty(secondDb.ChangeTracker.Entries());

        await using var read = _database.CreateContext();
        Assert.Equal(1, await read.Orders.CountAsync());
        Assert.Equal(1, await read.Set<OrderLine>().CountAsync());
        Assert.Equal(0, (await read.Set<DailyMenuEntry>().SingleAsync(
            entry => entry.Id == seed.EntryId)).AvailableStock);
        Assert.Equal(1, (await new EfPickupWindowRepository(read).GetByStartAsync(Pickup))!.BookedCount);
        Assert.Equal(0, (await new EfPickupWindowRepository(read).GetByStartAsync(secondPickup))!.BookedCount);
    }

    [Fact]
    public async Task CancelledSaveDiscardsPendingChanges()
    {
        var seed = await SeedAsync();
        await using var db = _database.CreateContext();
        var state = await LoadAndReserveAsync(db, seed.MenuId, seed.PickupStartsAt);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new EfOrderRepository(db).SaveAsync(
                state.Order, state.Menu, state.Window, cancellationToken: cancellation.Token));
        Assert.Empty(db.ChangeTracker.Entries());
        await db.SaveChangesAsync();
        await AssertUnchangedAsync(seed);
    }

    private static PlaceOrderHandler Handler(CampusCanteenDbContext db, DateTimeOffset? now = null) =>
        new(new EfDailyMenuRepository(db), new EfMenuItemRepository(db),
            new EfPickupWindowRepository(db), new EfOrderRepository(db), new EfStudentProfileRepository(db),
            new ManualTimeProvider(now ?? Now), Zone);

    private static PlaceOrderCommand Command(Seed seed) =>
        new(Guid.NewGuid(), seed.MenuId, seed.PickupStartsAt, seed.PickupStartsAt.AddMinutes(15),
            [new(seed.EntryId, 2)]);

    private async Task<Seed> SeedAsync(
        DateTimeOffset? pickup = null,
        bool published = true,
        bool full = false,
        int initialStock = 5,
        int secondInitialStock = 0)
    {
        await using var db = _database.CreateContext();
        var item = MenuItem.Create("Soup", "Soup", 12.5m, ["Carrot"], []).Value;
        var secondItem = MenuItem.Create("Pasta", "Pasta", 20m, ["Wheat"], ["Gluten"]).Value;
        db.MenuItems.AddRange(item, secondItem);
        await db.SaveChangesAsync();
        var menu = DailyMenu.Create(Day, new TimeOnly(10, 0)).Value;
        var entry = DailyMenuEntry.Create(item.Id, initialStock).Value;
        var secondEntry = DailyMenuEntry.Create(secondItem.Id, secondInitialStock).Value;
        menu.AddEntry(entry);
        menu.AddEntry(secondEntry);
        if (published) menu.Publish();
        await new EfDailyMenuRepository(db).AddAsync(menu);
        var start = pickup ?? Pickup;
        var window = PickupWindow.Create(start, start.AddMinutes(15), full ? 1 : 5).Value;
        if (full) window.Reserve();
        await new EfPickupWindowRepository(db).AddAsync(window);
        return new(menu.Id, entry.Id, secondEntry.Id, start);
    }

    private static async Task<(Order Order, DailyMenu Menu, PickupWindow Window)> LoadAndReserveAsync(
        CampusCanteenDbContext db, Guid menuId, DateTimeOffset pickup, Guid? entryId = null)
    {
        var menu = (await new EfDailyMenuRepository(db).GetByIdAsync(menuId))!;
        var window = (await new EfPickupWindowRepository(db).GetByStartAsync(pickup))!;
        var entry = entryId is Guid requestedEntryId
            ? menu.Entries.Single(e => e.Id == requestedEntryId)
            : menu.Entries.Single(e => e.InitialStock > 0);
        var line = OrderLine.Create(entry.Id, 1, 12.5m).Value;
        var order = Order.Create(Guid.NewGuid(), menu.Id, menu.Date, window,
            [line], new ManualTimeProvider(Now), Zone).Value;
        Assert.True(menu.ReservePortions(entry.Id, 1).IsSuccess);
        Assert.True(window.Reserve().IsSuccess);
        return (order, menu, window);
    }

    private async Task AssertUnchangedAsync(Seed seed, int bookings = 0)
    {
        await using var read = _database.CreateContext();
        Assert.Equal(0, await read.Orders.CountAsync());
        Assert.Equal(0, await read.Set<OrderLine>().CountAsync());
        Assert.Equal(5, (await read.Set<DailyMenuEntry>().SingleAsync(e => e.Id == seed.EntryId)).AvailableStock);
        Assert.Equal(bookings, (await read.PickupWindows.SingleAsync()).BookedCount);
    }

    public void Dispose() => _database.Dispose();
    private sealed record Seed(Guid MenuId, Guid EntryId, Guid SecondEntryId, DateTimeOffset PickupStartsAt);
}
