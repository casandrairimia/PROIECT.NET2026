using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Infrastructure.Repositories;
using CampusCanteen.Api.Tests.Fakes;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Tests.Infrastructure;

public sealed class OrderPersistenceTests : IDisposable
{
    private static readonly DateOnly MenuDate = new(2026, 10, 21);
    private static readonly TimeZoneInfo CampusTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById("Europe/Bucharest");
    private static readonly Guid StudentId =
        Guid.Parse("a17c4e92-6b35-4d81-9f20-7a3c5e8b0002");
    private static readonly Guid MenuItemId =
        Guid.Parse("a17c4e92-6b35-4d81-9f20-7a3c5e8b0004");
    private static readonly Guid OtherStudentId =
        Guid.Parse("a17c4e92-6b35-4d81-9f20-7a3c5e8b0005");

    private readonly SqliteTestDatabase _database = new();

    [Fact]
    public async Task Given_OrderAndReservedMenu_When_SavingAndReadingInFreshContext_Then_StateIsPreserved()
    {
        var clock = new ManualTimeProvider(new DateTimeOffset(2026, 10, 21, 6, 0, 0, TimeSpan.Zero));
        var menu = DailyMenu.Create(MenuDate, new TimeOnly(10, 0)).Value;
        var entry = DailyMenuEntry.Create(MenuItemId, 5).Value;
        menu.AddEntry(entry);
        menu.Publish();
        var pickupStart = new DateTimeOffset(2026, 10, 21, 12, 0, 0, TimeSpan.FromHours(3));
        var pickupWindow = PickupWindow.Create(pickupStart, pickupStart.AddMinutes(15), 4).Value;

        await using (var db = _database.CreateContext())
        {
            (await new EfDailyMenuRepository(db).AddAsync(menu)).IsSuccess.Should().BeTrue();
            (await new EfPickupWindowRepository(db).AddAsync(pickupWindow)).IsSuccess.Should().BeTrue();
        }

        Order order;
        Guid entryId;
        await using (var db = _database.CreateContext())
        {
            var storedMenu = await new EfDailyMenuRepository(db).GetByIdAsync(menu.Id);
            var storedWindow = await new EfPickupWindowRepository(db).GetByStartAsync(pickupStart);
            entryId = storedMenu!.Entries.Single().Id;
            storedMenu.ReservePortions(entryId, 2).IsSuccess.Should().BeTrue();
            storedWindow!.Reserve().IsSuccess.Should().BeTrue();

            var line = OrderLine.Create(entryId, 2, 12.50m).Value;
            order = Order.Create(
                StudentId,
                storedMenu.Id,
                MenuDate,
                storedWindow,
                [line],
                clock,
                CampusTimeZone).Value;

            var added = await new EfOrderRepository(db).AddAsync(order);
            added.IsSuccess.Should().BeTrue();
        }

        await using var readDb = _database.CreateContext();
        var repository = new EfOrderRepository(readDb);
        var storedOrder = await repository.GetByIdAsync(order.Id);
        var storedMenuAfterReservation = await new EfDailyMenuRepository(readDb).GetByIdAsync(menu.Id);
        var storedWindowAfterReservation = await new EfPickupWindowRepository(readDb).GetByStartAsync(pickupStart);

        storedOrder.Should().NotBeNull();
        storedOrder!.Id.Should().Be(order.Id);
        storedOrder.StudentId.Should().Be(StudentId);
        storedOrder.DailyMenuId.Should().Be(menu.Id);
        storedOrder.MenuDate.Should().Be(MenuDate);
        storedOrder.PlacedAt.Should().Be(clock.GetUtcNow());
        storedOrder.CancellationDeadline.Should()
            .Be(new DateTimeOffset(2026, 10, 21, 7, 0, 0, TimeSpan.Zero));
        storedOrder.PickupWindow.Id.Should().Be(pickupWindow.Id);
        storedOrder.PickupWindow.StartsAt.Should().Be(pickupStart);
        storedOrder.PickupWindow.EndsAt.Should().Be(pickupStart.AddMinutes(15));
        storedOrder.PickupWindow.Capacity.Should().Be(4);
        storedOrder.PickupWindow.BookedCount.Should().Be(1);
        storedOrder.Status.Should().Be(OrderStatus.Placed);
        storedOrder.TotalPrice.Should().Be(25m);
        storedOrder.Version.Should().Be(0);
        storedOrder.Lines.Should().ContainSingle();
        storedOrder.Lines[0].DailyMenuEntryId.Should().Be(entryId);
        storedOrder.Lines[0].Quantity.Should().Be(2);
        storedOrder.Lines[0].UnitPrice.Should().Be(12.50m);
        storedOrder.Lines[0].Subtotal.Should().Be(25m);

        var storedEntry = storedMenuAfterReservation!.Entries.Single();
        storedEntry.AvailableStock.Should().Be(3);
        storedEntry.Version.Should().Be(1);
        storedWindowAfterReservation!.BookedCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_StaleStockAndWindow_When_PlacingOrder_Then_ReturnsConflictAndPersistsNoOrder()
    {
        var clock = new ManualTimeProvider(new DateTimeOffset(2026, 10, 21, 6, 0, 0, TimeSpan.Zero));
        var menu = DailyMenu.Create(MenuDate, new TimeOnly(10, 0)).Value;
        var entry = DailyMenuEntry.Create(MenuItemId, 1).Value;
        menu.AddEntry(entry);
        menu.Publish();
        var pickupStart = new DateTimeOffset(2026, 10, 21, 12, 0, 0, TimeSpan.FromHours(3));
        var pickupWindow = PickupWindow.Create(pickupStart, pickupStart.AddMinutes(15), 1).Value;

        await using (var seedDb = _database.CreateContext())
        {
            (await new EfDailyMenuRepository(seedDb).AddAsync(menu)).IsSuccess.Should().BeTrue();
            (await new EfPickupWindowRepository(seedDb).AddAsync(pickupWindow)).IsSuccess.Should().BeTrue();
        }

        await using var losingDb = _database.CreateContext();
        await using var winningDb = _database.CreateContext();
        var losingMenu = await new EfDailyMenuRepository(losingDb).GetByIdAsync(menu.Id);
        var losingWindow = await new EfPickupWindowRepository(losingDb).GetByStartAsync(pickupStart);
        var winningMenu = await new EfDailyMenuRepository(winningDb).GetByIdAsync(menu.Id);
        var winningWindow = await new EfPickupWindowRepository(winningDb).GetByStartAsync(pickupStart);

        losingMenu!.ReservePortions(entry.Id, 1).IsSuccess.Should().BeTrue();
        losingWindow!.Reserve().IsSuccess.Should().BeTrue();
        winningMenu!.ReservePortions(entry.Id, 1).IsSuccess.Should().BeTrue();
        winningWindow!.Reserve().IsSuccess.Should().BeTrue();
        await winningDb.SaveChangesAsync();

        var losingOrder = Order.Create(
            StudentId,
            menu.Id,
            MenuDate,
            losingWindow,
            [OrderLine.Create(entry.Id, 1, 12.50m).Value],
            clock,
            CampusTimeZone).Value;

        var result = await new EfOrderRepository(losingDb).AddAsync(losingOrder);

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("Order.ConcurrencyConflict");
        losingDb.ChangeTracker.Entries().Should().BeEmpty();

        await using var verifyDb = _database.CreateContext();
        (await verifyDb.Orders.CountAsync()).Should().Be(0);
        var storedMenu = await new EfDailyMenuRepository(verifyDb).GetByIdAsync(menu.Id);
        storedMenu!.Entries.Single().AvailableStock.Should().Be(0);
        storedMenu.Entries.Single().Version.Should().Be(1);
        var storedWindow = await new EfPickupWindowRepository(verifyDb).GetByStartAsync(pickupStart);
        storedWindow!.BookedCount.Should().Be(1);
        storedWindow.Version.Should().Be(1);
    }

    [Fact]
    public async Task Given_PlacedOrderBeforeDeadline_When_CancellingAndUpdating_Then_RestoresStockAndWindowSeat()
    {
        var clock = new ManualTimeProvider(new DateTimeOffset(2026, 10, 21, 6, 0, 0, TimeSpan.Zero));
        var menu = DailyMenu.Create(MenuDate, new TimeOnly(10, 0)).Value;
        var entry = DailyMenuEntry.Create(MenuItemId, 5).Value;
        menu.AddEntry(entry);
        menu.Publish();
        var pickupStart = new DateTimeOffset(2026, 10, 21, 12, 0, 0, TimeSpan.FromHours(3));
        var pickupWindow = PickupWindow.Create(pickupStart, pickupStart.AddMinutes(15), 4).Value;

        await using (var seedDb = _database.CreateContext())
        {
            (await new EfDailyMenuRepository(seedDb).AddAsync(menu)).IsSuccess.Should().BeTrue();
            (await new EfPickupWindowRepository(seedDb).AddAsync(pickupWindow)).IsSuccess.Should().BeTrue();
        }

        Order order;
        Guid entryId;
        await using (var placeDb = _database.CreateContext())
        {
            var storedMenu = await new EfDailyMenuRepository(placeDb).GetByIdAsync(menu.Id);
            var storedWindow = await new EfPickupWindowRepository(placeDb).GetByStartAsync(pickupStart);
            entryId = storedMenu!.Entries.Single().Id;
            storedMenu.ReservePortions(entryId, 2).IsSuccess.Should().BeTrue();
            storedWindow!.Reserve().IsSuccess.Should().BeTrue();
            order = Order.Create(
                StudentId,
                storedMenu.Id,
                MenuDate,
                storedWindow,
                [OrderLine.Create(entryId, 2, 12.50m).Value],
                clock,
                CampusTimeZone).Value;
            (await new EfOrderRepository(placeDb).AddAsync(order)).IsSuccess.Should().BeTrue();
        }

        await using (var cancelDb = _database.CreateContext())
        {
            var orderRepository = new EfOrderRepository(cancelDb);
            var storedOrder = await orderRepository.GetByIdAsync(order.Id);
            var storedMenu = await new EfDailyMenuRepository(cancelDb).GetByIdAsync(menu.Id);

            storedOrder!.Cancel(clock).IsSuccess.Should().BeTrue();
            foreach (var line in storedOrder.Lines)
                storedMenu!.ReleasePortions(line.DailyMenuEntryId, line.Quantity).IsSuccess.Should().BeTrue();
            storedOrder.PickupWindow.Release().IsSuccess.Should().BeTrue();

            (await orderRepository.UpdateAsync(storedOrder)).IsSuccess.Should().BeTrue();
        }

        await using var verifyDb = _database.CreateContext();
        var cancelled = await new EfOrderRepository(verifyDb).GetByIdAsync(order.Id);
        var restoredMenu = await new EfDailyMenuRepository(verifyDb).GetByIdAsync(menu.Id);

        cancelled!.Status.Should().Be(OrderStatus.Cancelled);
        cancelled.Version.Should().Be(1);
        restoredMenu!.Entries.Single().AvailableStock.Should().Be(5);
        restoredMenu.Entries.Single().Version.Should().Be(2);
        cancelled.PickupWindow.BookedCount.Should().Be(0);
        cancelled.PickupWindow.Version.Should().Be(2);
    }

    [Fact]
    public async Task Given_DetachedCancelledOrder_When_UpdatingWithTrackedMenu_Then_PersistsCancellationAndReleases()
    {
        var clock = new ManualTimeProvider(new DateTimeOffset(2026, 10, 21, 6, 0, 0, TimeSpan.Zero));
        var menu = DailyMenu.Create(MenuDate, new TimeOnly(10, 0)).Value;
        var entry = DailyMenuEntry.Create(MenuItemId, 3).Value;
        menu.AddEntry(entry);
        menu.Publish();
        var pickupStart = new DateTimeOffset(2026, 10, 21, 12, 0, 0, TimeSpan.FromHours(3));
        var pickupWindow = PickupWindow.Create(pickupStart, pickupStart.AddMinutes(15), 3).Value;

        await using (var seedDb = _database.CreateContext())
        {
            (await new EfDailyMenuRepository(seedDb).AddAsync(menu)).IsSuccess.Should().BeTrue();
            (await new EfPickupWindowRepository(seedDb).AddAsync(pickupWindow)).IsSuccess.Should().BeTrue();
        }

        Order order;
        await using (var placeDb = _database.CreateContext())
        {
            var storedMenu = await new EfDailyMenuRepository(placeDb).GetByIdAsync(menu.Id);
            var storedWindow = await new EfPickupWindowRepository(placeDb).GetByStartAsync(pickupStart);
            storedMenu!.ReservePortions(entry.Id, 1).IsSuccess.Should().BeTrue();
            storedWindow!.Reserve().IsSuccess.Should().BeTrue();
            order = Order.Create(
                StudentId,
                menu.Id,
                MenuDate,
                storedWindow,
                [OrderLine.Create(entry.Id, 1, 12.50m).Value],
                clock,
                CampusTimeZone).Value;
            (await new EfOrderRepository(placeDb).AddAsync(order)).IsSuccess.Should().BeTrue();
        }

        Order detachedOrder;
        await using (var readDb = _database.CreateContext())
            detachedOrder = (await new EfOrderRepository(readDb).GetByIdAsync(order.Id))!;

        detachedOrder.Cancel(clock).IsSuccess.Should().BeTrue();
        detachedOrder.PickupWindow.Release().IsSuccess.Should().BeTrue();

        await using (var updateDb = _database.CreateContext())
        {
            var trackedMenu = await new EfDailyMenuRepository(updateDb).GetByIdAsync(menu.Id);
            trackedMenu!.ReleasePortions(entry.Id, 1).IsSuccess.Should().BeTrue();

            var updated = await new EfOrderRepository(updateDb).UpdateAsync(detachedOrder);

            updated.IsSuccess.Should().BeTrue();
        }

        await using var verifyDb = _database.CreateContext();
        var storedOrder = await new EfOrderRepository(verifyDb).GetByIdAsync(order.Id);
        var storedMenuAfterCancellation = await new EfDailyMenuRepository(verifyDb).GetByIdAsync(menu.Id);

        storedOrder!.Status.Should().Be(OrderStatus.Cancelled);
        storedOrder.Version.Should().Be(1);
        storedOrder.PickupWindow.BookedCount.Should().Be(0);
        storedOrder.PickupWindow.Version.Should().Be(2);
        storedMenuAfterCancellation!.Entries.Single().AvailableStock.Should().Be(3);
        storedMenuAfterCancellation.Entries.Single().Version.Should().Be(2);
    }

    [Fact]
    public async Task Given_CompetingReservation_When_CancellingOrder_Then_KeepsWinningReservationAndPlacedOrder()
    {
        var clock = new ManualTimeProvider(new DateTimeOffset(2026, 10, 21, 6, 0, 0, TimeSpan.Zero));
        var menu = DailyMenu.Create(MenuDate, new TimeOnly(10, 0)).Value;
        var entry = DailyMenuEntry.Create(MenuItemId, 2).Value;
        menu.AddEntry(entry);
        menu.Publish();
        var pickupStart = new DateTimeOffset(2026, 10, 21, 12, 0, 0, TimeSpan.FromHours(3));
        var pickupWindow = PickupWindow.Create(pickupStart, pickupStart.AddMinutes(15), 2).Value;

        await using (var seedDb = _database.CreateContext())
        {
            (await new EfDailyMenuRepository(seedDb).AddAsync(menu)).IsSuccess.Should().BeTrue();
            (await new EfPickupWindowRepository(seedDb).AddAsync(pickupWindow)).IsSuccess.Should().BeTrue();
        }

        Order firstOrder;
        await using (var placeDb = _database.CreateContext())
        {
            var storedMenu = await new EfDailyMenuRepository(placeDb).GetByIdAsync(menu.Id);
            var storedWindow = await new EfPickupWindowRepository(placeDb).GetByStartAsync(pickupStart);
            storedMenu!.ReservePortions(entry.Id, 1).IsSuccess.Should().BeTrue();
            storedWindow!.Reserve().IsSuccess.Should().BeTrue();
            firstOrder = Order.Create(
                StudentId,
                menu.Id,
                MenuDate,
                storedWindow,
                [OrderLine.Create(entry.Id, 1, 12.50m).Value],
                clock,
                CampusTimeZone).Value;
            (await new EfOrderRepository(placeDb).AddAsync(firstOrder)).IsSuccess.Should().BeTrue();
        }

        await using var cancelDb = _database.CreateContext();
        await using var competingDb = _database.CreateContext();
        var orderRepository = new EfOrderRepository(cancelDb);
        var orderToCancel = await orderRepository.GetByIdAsync(firstOrder.Id);
        var menuToRestore = await new EfDailyMenuRepository(cancelDb).GetByIdAsync(menu.Id);
        var competingMenu = await new EfDailyMenuRepository(competingDb).GetByIdAsync(menu.Id);
        var competingWindow = await new EfPickupWindowRepository(competingDb).GetByStartAsync(pickupStart);

        competingMenu!.ReservePortions(entry.Id, 1).IsSuccess.Should().BeTrue();
        competingWindow!.Reserve().IsSuccess.Should().BeTrue();
        var competingOrder = Order.Create(
            StudentId,
            menu.Id,
            MenuDate,
            competingWindow,
            [OrderLine.Create(entry.Id, 1, 12.50m).Value],
            clock,
            CampusTimeZone).Value;
        (await new EfOrderRepository(competingDb).AddAsync(competingOrder)).IsSuccess.Should().BeTrue();

        orderToCancel!.Cancel(clock).IsSuccess.Should().BeTrue();
        menuToRestore!.ReleasePortions(entry.Id, 1).IsSuccess.Should().BeTrue();
        orderToCancel.PickupWindow.Release().IsSuccess.Should().BeTrue();

        var result = await orderRepository.UpdateAsync(orderToCancel);

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("Order.ConcurrencyConflict");
        cancelDb.ChangeTracker.Entries().Should().BeEmpty();

        await using var verifyDb = _database.CreateContext();
        (await verifyDb.Orders.CountAsync()).Should().Be(2);
        var storedCancelledOrder = await new EfOrderRepository(verifyDb).GetByIdAsync(firstOrder.Id);
        storedCancelledOrder!.Status.Should().Be(OrderStatus.Placed);
        storedCancelledOrder.Version.Should().Be(0);
        var verifiedMenu = await new EfDailyMenuRepository(verifyDb).GetByIdAsync(menu.Id);
        verifiedMenu!.Entries.Single().AvailableStock.Should().Be(0);
        verifiedMenu.Entries.Single().Version.Should().Be(2);
        var verifiedWindow = await new EfPickupWindowRepository(verifyDb).GetByStartAsync(pickupStart);
        verifiedWindow!.BookedCount.Should().Be(2);
        verifiedWindow.Version.Should().Be(2);
    }

    [Fact]
    public async Task Given_ExistingOrder_When_AddingSameOrderAgain_Then_ReturnsConflictAndKeepsSingleOrder()
    {
        var clock = new ManualTimeProvider(new DateTimeOffset(2026, 10, 21, 6, 0, 0, TimeSpan.Zero));
        var menu = DailyMenu.Create(MenuDate, new TimeOnly(10, 0)).Value;
        var entry = DailyMenuEntry.Create(MenuItemId, 3).Value;
        menu.AddEntry(entry);
        menu.Publish();
        var pickupStart = new DateTimeOffset(2026, 10, 21, 12, 0, 0, TimeSpan.FromHours(3));
        var pickupWindow = PickupWindow.Create(pickupStart, pickupStart.AddMinutes(15), 3).Value;

        await using var db = _database.CreateContext();
        (await new EfDailyMenuRepository(db).AddAsync(menu)).IsSuccess.Should().BeTrue();
        (await new EfPickupWindowRepository(db).AddAsync(pickupWindow)).IsSuccess.Should().BeTrue();

        var storedMenu = await new EfDailyMenuRepository(db).GetByIdAsync(menu.Id);
        var storedWindow = await new EfPickupWindowRepository(db).GetByStartAsync(pickupStart);
        storedMenu!.ReservePortions(entry.Id, 1).IsSuccess.Should().BeTrue();
        storedWindow!.Reserve().IsSuccess.Should().BeTrue();
        var order = Order.Create(
            StudentId,
            menu.Id,
            MenuDate,
            storedWindow,
            [OrderLine.Create(entry.Id, 1, 12.50m).Value],
            clock,
            CampusTimeZone).Value;
        var repository = new EfOrderRepository(db);

        var firstAdd = await repository.AddAsync(order);
        var duplicateAdd = await repository.AddAsync(order);

        firstAdd.IsSuccess.Should().BeTrue();
        duplicateAdd.IsFailure.Should().BeTrue();
        duplicateAdd.Error.Type.Should().Be(ErrorType.Conflict);
        duplicateAdd.Error.Code.Should().Be("Order.DuplicateId");
        (await db.Orders.CountAsync()).Should().Be(1);
        storedMenu.Entries.Single().AvailableStock.Should().Be(2);
        storedWindow.BookedCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_OrdersForDifferentStudentsAndWindows_When_QueryingOrders_Then_ReturnsMatchingOrdersInOrder()
    {
        var menu = DailyMenu.Create(MenuDate, new TimeOnly(10, 0)).Value;
        menu.AddEntry(DailyMenuEntry.Create(MenuItemId, 10).Value);
        menu.Publish();

        var firstWindowStart = new DateTimeOffset(2026, 10, 21, 12, 0, 0, TimeSpan.FromHours(3));
        var secondWindowStart = firstWindowStart.AddMinutes(15);
        var firstWindow = PickupWindow.Create(firstWindowStart, firstWindowStart.AddMinutes(15), 5).Value;
        var secondWindow = PickupWindow.Create(secondWindowStart, secondWindowStart.AddMinutes(15), 5).Value;

        await using (var seedDb = _database.CreateContext())
        {
            (await new EfDailyMenuRepository(seedDb).AddAsync(menu)).IsSuccess.Should().BeTrue();
            (await new EfPickupWindowRepository(seedDb).AddAsync(firstWindow)).IsSuccess.Should().BeTrue();
            (await new EfPickupWindowRepository(seedDb).AddAsync(secondWindow)).IsSuccess.Should().BeTrue();
        }

        var firstPlaced = new DateTimeOffset(2026, 10, 21, 6, 0, 0, TimeSpan.Zero);
        var secondPlaced = firstPlaced.AddMinutes(1);
        var thirdPlaced = firstPlaced.AddMinutes(2);
        var fourthPlaced = firstPlaced.AddMinutes(3);

        var firstStudentFirstWindow = await PlaceOrderAsync(
            menu.Id, firstWindowStart, StudentId, firstPlaced);
        var otherStudentFirstWindow = await PlaceOrderAsync(
            menu.Id, firstWindowStart, OtherStudentId, secondPlaced);
        var firstStudentSecondWindow = await PlaceOrderAsync(
            menu.Id, secondWindowStart, StudentId, thirdPlaced);
        var firstStudentFirstWindowAgain = await PlaceOrderAsync(
            menu.Id, firstWindowStart, StudentId, fourthPlaced);

        await using var queryDb = _database.CreateContext();
        var repository = new EfOrderRepository(queryDb);

        var studentOrders = await repository.GetByStudentIdAsync(StudentId);
        var windowOrders = await repository.GetByPickupWindowIdAsync(firstWindow.Id);
        var noOrders = await repository.GetByStudentIdAsync(Guid.NewGuid());

        studentOrders.Select(order => order.Id).Should().Equal(
            firstStudentFirstWindowAgain.Id,
            firstStudentSecondWindow.Id,
            firstStudentFirstWindow.Id);
        studentOrders.Should().OnlyContain(order => order.StudentId == StudentId);
        studentOrders.Should().OnlyContain(order => order.Lines.Count == 1 && order.PickupWindow != null);
        windowOrders.Select(order => order.Id).Should().Equal(
            firstStudentFirstWindow.Id,
            otherStudentFirstWindow.Id,
            firstStudentFirstWindowAgain.Id);
        windowOrders.Should().OnlyContain(order => order.PickupWindow.Id == firstWindow.Id);
        noOrders.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_OrderDoesNotExist_When_ReadingOrUpdating_Then_ReturnsMissingWithoutWriting()
    {
        var pickupStart = new DateTimeOffset(2026, 10, 21, 12, 0, 0, TimeSpan.FromHours(3));
        var pickupWindow = PickupWindow.Create(pickupStart, pickupStart.AddMinutes(15), 2).Value;
        var order = Order.Create(
            StudentId,
            Guid.NewGuid(),
            MenuDate,
            pickupWindow,
            [OrderLine.Create(Guid.NewGuid(), 1, 12.50m).Value],
            new ManualTimeProvider(new DateTimeOffset(2026, 10, 21, 6, 0, 0, TimeSpan.Zero)),
            CampusTimeZone).Value;

        await using var db = _database.CreateContext();
        var repository = new EfOrderRepository(db);

        var missing = await repository.GetByIdAsync(order.Id);
        var updated = await repository.UpdateAsync(order);

        missing.Should().BeNull();
        updated.IsFailure.Should().BeTrue();
        updated.Error.Type.Should().Be(ErrorType.NotFound);
        updated.Error.Code.Should().Be("Order.NotFound");
        (await db.Orders.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Given_NullOrder_When_AddingOrUpdating_Then_ReturnsValidationWithoutWriting()
    {
        await using var db = _database.CreateContext();
        var repository = new EfOrderRepository(db);

        var added = await repository.AddAsync(null!);
        var updated = await repository.UpdateAsync(null!);

        added.IsFailure.Should().BeTrue();
        added.Error.Type.Should().Be(ErrorType.Validation);
        added.Error.Code.Should().Be("Order.Required");
        updated.IsFailure.Should().BeTrue();
        updated.Error.Type.Should().Be(ErrorType.Validation);
        updated.Error.Code.Should().Be("Order.Required");
        (await db.Orders.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Given_PlacedOrder_When_MarkingPickedUpAndUpdating_Then_PersistsStatusWithoutReleasingReservations()
    {
        var order = await CreatePlacedOrderAsync();

        await using (var updateDb = _database.CreateContext())
        {
            var repository = new EfOrderRepository(updateDb);
            var storedOrder = await repository.GetByIdAsync(order.Id);

            storedOrder!.MarkPickedUp().IsSuccess.Should().BeTrue();
            (await repository.UpdateAsync(storedOrder)).IsSuccess.Should().BeTrue();
        }

        await using var verifyDb = _database.CreateContext();
        var stored = await new EfOrderRepository(verifyDb).GetByIdAsync(order.Id);
        var menu = await new EfDailyMenuRepository(verifyDb).GetByIdAsync(order.DailyMenuId);

        stored!.Status.Should().Be(OrderStatus.PickedUp);
        stored.Version.Should().Be(1);
        stored.PickupWindow.BookedCount.Should().Be(1);
        menu!.Entries.Single().AvailableStock.Should().Be(9);
    }

    [Fact]
    public async Task Given_EndedPickupWindow_When_MarkingNoShowAndUpdating_Then_PersistsStatusWithoutReleasingReservations()
    {
        var order = await CreatePlacedOrderAsync();
        var clock = new ManualTimeProvider(order.PickupWindow.EndsAt);

        await using (var updateDb = _database.CreateContext())
        {
            var repository = new EfOrderRepository(updateDb);
            var storedOrder = await repository.GetByIdAsync(order.Id);

            storedOrder!.MarkNoShow(clock).IsSuccess.Should().BeTrue();
            (await repository.UpdateAsync(storedOrder)).IsSuccess.Should().BeTrue();
        }

        await using var verifyDb = _database.CreateContext();
        var stored = await new EfOrderRepository(verifyDb).GetByIdAsync(order.Id);
        var menu = await new EfDailyMenuRepository(verifyDb).GetByIdAsync(order.DailyMenuId);

        stored!.Status.Should().Be(OrderStatus.NoShow);
        stored.Version.Should().Be(1);
        stored.PickupWindow.BookedCount.Should().Be(1);
        menu!.Entries.Single().AvailableStock.Should().Be(9);
    }

    [Fact]
    public async Task Given_CompetingStatusUpdates_When_SavingStaleOrder_Then_ReturnsConflictAndKeepsWinner()
    {
        var order = await CreatePlacedOrderAsync();
        await using var firstDb = _database.CreateContext();
        await using var secondDb = _database.CreateContext();
        var firstRepository = new EfOrderRepository(firstDb);
        var secondRepository = new EfOrderRepository(secondDb);
        var firstOrder = await firstRepository.GetByIdAsync(order.Id);
        var secondOrder = await secondRepository.GetByIdAsync(order.Id);

        firstOrder!.MarkPickedUp().IsSuccess.Should().BeTrue();
        (await firstRepository.UpdateAsync(firstOrder)).IsSuccess.Should().BeTrue();
        secondOrder!.Cancel(new ManualTimeProvider(order.PlacedAt)).IsSuccess.Should().BeTrue();

        var result = await secondRepository.UpdateAsync(secondOrder);

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("Order.ConcurrencyConflict");
        secondDb.ChangeTracker.Entries().Should().BeEmpty();

        await using var verifyDb = _database.CreateContext();
        var stored = await new EfOrderRepository(verifyDb).GetByIdAsync(order.Id);
        stored!.Status.Should().Be(OrderStatus.PickedUp);
        stored.Version.Should().Be(1);
        stored.PickupWindow.BookedCount.Should().Be(1);
        var menu = await new EfDailyMenuRepository(verifyDb).GetByIdAsync(order.DailyMenuId);
        menu!.Entries.Single().AvailableStock.Should().Be(9);
    }

    private async Task<Order> CreatePlacedOrderAsync()
    {
        var menu = DailyMenu.Create(MenuDate, new TimeOnly(10, 0)).Value;
        menu.AddEntry(DailyMenuEntry.Create(MenuItemId, 10).Value);
        menu.Publish();
        var pickupStart = new DateTimeOffset(2026, 10, 21, 12, 0, 0, TimeSpan.FromHours(3));
        var window = PickupWindow.Create(pickupStart, pickupStart.AddMinutes(15), 3).Value;

        await using (var seedDb = _database.CreateContext())
        {
            (await new EfDailyMenuRepository(seedDb).AddAsync(menu)).IsSuccess.Should().BeTrue();
            (await new EfPickupWindowRepository(seedDb).AddAsync(window)).IsSuccess.Should().BeTrue();
        }

        return await PlaceOrderAsync(
            menu.Id,
            pickupStart,
            StudentId,
            new DateTimeOffset(2026, 10, 21, 6, 0, 0, TimeSpan.Zero));
    }

    private async Task<Order> PlaceOrderAsync(
        Guid menuId,
        DateTimeOffset pickupStart,
        Guid studentId,
        DateTimeOffset placedAt)
    {
        await using var db = _database.CreateContext();
        var menu = await new EfDailyMenuRepository(db).GetByIdAsync(menuId);
        var window = await new EfPickupWindowRepository(db).GetByStartAsync(pickupStart);
        var entryId = menu!.Entries.Single().Id;

        menu.ReservePortions(entryId, 1).IsSuccess.Should().BeTrue();
        window!.Reserve().IsSuccess.Should().BeTrue();

        var order = Order.Create(
            studentId,
            menuId,
            MenuDate,
            window,
            [OrderLine.Create(entryId, 1, 12.50m).Value],
            new ManualTimeProvider(placedAt),
            CampusTimeZone).Value;
        (await new EfOrderRepository(db).AddAsync(order)).IsSuccess.Should().BeTrue();

        return order;
    }

    public void Dispose() => _database.Dispose();
}
