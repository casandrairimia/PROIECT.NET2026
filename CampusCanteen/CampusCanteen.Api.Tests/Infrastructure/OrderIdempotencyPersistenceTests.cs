using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Infrastructure.Repositories;
using CampusCanteen.Api.Tests.Fakes;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Tests.Infrastructure;

public sealed class OrderIdempotencyPersistenceTests : IDisposable
{
    private const string Key = "persistence-key";
    private static readonly DateOnly Day = new(2026, 11, 2);
    private static readonly DateTimeOffset Pickup = new(2026, 11, 2, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = Pickup.AddHours(-3);
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Bucharest");
    private static readonly Guid StudentId = Guid.Parse("5f0c1d2e-3a4b-4c5d-8e9f-0a1b2c3d4e5f");
    private readonly SqliteTestDatabase _database = new();

    [Fact]
    public async Task Given_SameKeyCommittedAfterLookup_When_PlacingOrder_Then_ReturnsCommittedOrderAndDiscardsReservation()
    {
        var seed = await SeedAsync();
        var command = Command(seed);
        await using var winnerDb = _database.CreateContext();
        await using var loserDb = _database.CreateContext();
        Result<PlaceOrderResponse>? winner = null;
        // The winner commits after the loser's first lookup, as with two concurrent requests.
        var loserOrders = new CommitBeforeFirstLookupOrderRepository(new EfOrderRepository(loserDb),
            async () => winner = await Handler(winnerDb, new EfOrderRepository(winnerDb)).HandleAsync(command));

        var result = await Handler(loserDb, loserOrders).HandleAsync(command);

        winner!.IsSuccess.Should().BeTrue();
        result.IsSuccess.Should().BeTrue();
        result.Value.OrderId.Should().Be(winner.Value.OrderId);
        loserDb.ChangeTracker.Entries().Should().BeEmpty();
        await using var read = _database.CreateContext();
        (await read.Orders.SingleAsync()).Id.Should().Be(winner.Value.OrderId);
        (await read.Set<DailyMenuEntry>().SingleAsync()).AvailableStock.Should().Be(3);
        (await read.PickupWindows.SingleAsync()).BookedCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_StoredKeyForDifferentOrder_When_PlacingOrder_Then_ReturnsConflictWithoutChanges()
    {
        var seed = await SeedAsync();
        await using (var firstDb = _database.CreateContext())
            (await Handler(firstDb).HandleAsync(Command(seed))).IsSuccess.Should().BeTrue();
        await using var db = _database.CreateContext();

        var result = await Handler(db).HandleAsync(Command(seed) with { Lines = [new(seed.EntryId, 1)] });

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Order.IdempotencyKeyReused");
        result.Error.Type.Should().Be(ErrorType.Conflict);
        await using var read = _database.CreateContext();
        (await read.Orders.CountAsync()).Should().Be(1);
        (await read.Set<DailyMenuEntry>().SingleAsync()).AvailableStock.Should().Be(3);
    }

    [Fact]
    public async Task Given_DuplicateKeyInsert_When_SavingSecondOrder_Then_ReturnsConflictAndKeepsFirstOrder()
    {
        var first = await SeedAsync();
        var secondPickup = Pickup.AddMinutes(30);
        await using (var setup = _database.CreateContext())
            (await new EfPickupWindowRepository(setup).AddAsync(
                PickupWindow.Create(secondPickup, secondPickup.AddMinutes(15), 5).Value)).IsSuccess.Should().BeTrue();
        var second = first with { PickupStartsAt = secondPickup };
        await using var firstDb = _database.CreateContext();
        await using var secondDb = _database.CreateContext();
        var firstState = await LoadAndReserveAsync(firstDb, first);
        var secondState = await LoadAndReserveAsync(secondDb, second);
        (await new EfOrderRepository(firstDb).SaveAsync(firstState.Order, firstState.Menu, firstState.Window,
            KeyFor(firstState.Order))).IsSuccess.Should().BeTrue();

        var result = await new EfOrderRepository(secondDb).SaveAsync(
            secondState.Order, secondState.Menu, secondState.Window, KeyFor(secondState.Order));

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Conflict);
        secondDb.ChangeTracker.Entries().Should().BeEmpty();
        await using var read = _database.CreateContext();
        (await read.Orders.SingleAsync()).Id.Should().Be(firstState.Order.Id);
        (await read.OrderIdempotencyKeys.SingleAsync()).OrderId.Should().Be(firstState.Order.Id);
        (await read.Set<DailyMenuEntry>().SingleAsync(e => e.Id == second.EntryId)).AvailableStock.Should().Be(4);
        (await read.PickupWindows.SingleAsync(w => w.StartsAt == second.PickupStartsAt)).BookedCount.Should().Be(0);
    }

    private static PlaceOrderHandler Handler(CampusCanteenDbContext db, IOrderRepository? orders = null) =>
        new(new EfDailyMenuRepository(db), new EfMenuItemRepository(db), new EfPickupWindowRepository(db),
            orders ?? new EfOrderRepository(db), new EfStudentProfileRepository(db), new ManualTimeProvider(Now), Zone);

    private static PlaceOrderCommand Command(Seed seed) =>
        new(StudentId, seed.MenuId, seed.PickupStartsAt, seed.PickupStartsAt.AddMinutes(15),
            [new(seed.EntryId, 2)], IdempotencyKey: Key);

    private static OrderIdempotencyKey KeyFor(Order order) =>
        OrderIdempotencyKey.Create(StudentId, Key, new string('A', 64), order.Id, Now).Value;

    private async Task<Seed> SeedAsync(DateTimeOffset? pickup = null)
    {
        await using var db = _database.CreateContext();
        var item = MenuItem.Create("Soup", "Soup", 12.5m, ["Carrot"], []).Value;
        db.MenuItems.Add(item);
        await db.SaveChangesAsync();
        var menu = DailyMenu.Create(Day, new TimeOnly(10, 0)).Value;
        var entry = DailyMenuEntry.Create(item.Id, 5).Value;
        menu.AddEntry(entry);
        menu.Publish();
        await new EfDailyMenuRepository(db).AddAsync(menu);
        var start = pickup ?? Pickup;
        await new EfPickupWindowRepository(db).AddAsync(PickupWindow.Create(start, start.AddMinutes(15), 5).Value);
        return new(menu.Id, entry.Id, start);
    }

    private static async Task<(Order Order, DailyMenu Menu, PickupWindow Window)> LoadAndReserveAsync(
        CampusCanteenDbContext db, Seed seed)
    {
        var menu = (await new EfDailyMenuRepository(db).GetByIdAsync(seed.MenuId))!;
        var window = (await new EfPickupWindowRepository(db).GetByStartAsync(seed.PickupStartsAt))!;
        var order = Order.Create(StudentId, menu.Id, menu.Date, window,
            [OrderLine.Create(seed.EntryId, 1, 12.5m).Value], new ManualTimeProvider(Now), Zone).Value;
        menu.ReservePortions(seed.EntryId, 1).IsSuccess.Should().BeTrue();
        window.Reserve().IsSuccess.Should().BeTrue();
        return (order, menu, window);
    }

    public void Dispose() => _database.Dispose();

    private sealed record Seed(Guid MenuId, Guid EntryId, DateTimeOffset PickupStartsAt);

    // Runs a competing placement right after the first key lookup, before this request saves.
    private sealed class CommitBeforeFirstLookupOrderRepository(IOrderRepository inner, Func<Task> commitCompetitor)
        : IOrderRepository
    {
        private bool _competitorCommitted;

        public async Task<OrderIdempotencyKey?> GetIdempotencyKeyAsync(Guid studentId, string key,
            CancellationToken ct = default)
        {
            var existing = await inner.GetIdempotencyKeyAsync(studentId, key, ct);
            if (_competitorCommitted)
                return existing;

            _competitorCommitted = true;
            await commitCompetitor();
            return existing;
        }

        public Task<Result<bool>> SaveAsync(Order order, DailyMenu menu, PickupWindow pickupWindow,
            OrderIdempotencyKey? idempotencyKey = null, CancellationToken cancellationToken = default) =>
            inner.SaveAsync(order, menu, pickupWindow, idempotencyKey, cancellationToken);

        public Task<IReadOnlyDictionary<Guid, OrderedMenuItem>> GetOrderedMenuItemsAsync(
            Guid[] entryIds, CancellationToken cancellationToken) =>
            inner.GetOrderedMenuItemsAsync(entryIds, cancellationToken);

        public Task<Result<Order?>> GetByIdAsync(Guid orderId, CancellationToken cancellationToken = default) =>
            inner.GetByIdAsync(orderId, cancellationToken);

        public Task<Result<(IReadOnlyList<Order> Orders, int TotalCount)>> GetOrdersByStudentIdAsync(
            Guid studentId, OrderStatus? status, int page, int pageSize, CancellationToken cancellationToken = default) =>
            inner.GetOrdersByStudentIdAsync(studentId, status, page, pageSize, cancellationToken);

        public Task<Result<Order?>> GetByIdForUpdateAsync(Guid orderId, CancellationToken cancellationToken = default) =>
            inner.GetByIdForUpdateAsync(orderId, cancellationToken);

        public Task<Result<Order?>> GetByPickupCodeAsync(string pickupCode, bool forUpdate = false,
            CancellationToken cancellationToken = default) =>
            inner.GetByPickupCodeAsync(pickupCode, forUpdate, cancellationToken);

        public Task<Result<bool>> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            inner.SaveChangesAsync(cancellationToken);

        public void DiscardChanges() => inner.DiscardChanges();
    }
}
