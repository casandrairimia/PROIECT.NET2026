using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Infrastructure.Repositories;
using CampusCanteen.Api.Tests.Fakes;
using CampusCanteen.Api.Tests.IntegrationTests;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Tests.Infrastructure;

public sealed class ConcurrentLastPortionPersistenceTests
{
    [Fact]
    public async Task Given_ConcurrentOrdersForLastPortion_When_Saving_Then_OnlyOneOrderAndReservationPersist()
    {
        using var factory = new SqliteWebApplicationFactory();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory, stock: 1, capacity: 1);
        var secondPickup = seed.Pickup.AddMinutes(15);
        await IntegrationTestData.SeedPickupWindowAsync(factory, secondPickup, capacity: 1);

        var firstDb = factory.CreateScopedService<CampusCanteenDbContext>();
        var secondDb = factory.CreateScopedService<CampusCanteenDbContext>();
        var first = await ReserveLastPortionAsync(firstDb, seed, seed.Pickup);
        var second = await ReserveLastPortionAsync(secondDb, seed, secondPickup);
        var saveBarrier = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var readyCount = 0;

        async Task<Result<bool>> SaveWhenBothAreReady(
            CampusCanteenDbContext db,
            (Order Order, DailyMenu Menu, PickupWindow Window) state)
        {
            if (Interlocked.Increment(ref readyCount) == 2)
                saveBarrier.TrySetResult(true);

            await saveBarrier.Task;
            return await new EfOrderRepository(db).SaveAsync(state.Order, state.Menu, state.Window);
        }

        var saves = await Task.WhenAll(
            SaveWhenBothAreReady(firstDb, first),
            SaveWhenBothAreReady(secondDb, second));

        Assert.Single(saves, result => result.IsSuccess);
        Assert.Single(saves, result => result.IsFailure);
        var losingDb = saves[0].IsFailure ? firstDb : secondDb;
        Assert.Empty(losingDb.ChangeTracker.Entries());

        var orders = await factory.CreateScopedService<CampusCanteenDbContext>()
            .Orders.AsNoTracking().ToListAsync();
        var menu = await IntegrationTestData.ReadDailyMenusAsync(factory);
        var windows = await IntegrationTestData.ReadPickupWindowsAsync(factory);

        Assert.Single(orders);
        Assert.Equal(0, Assert.Single(Assert.Single(menu).Entries).AvailableStock);
        var expectedBookings = saves[0].IsSuccess ? new[] { 1, 0 } : new[] { 0, 1 };
        Assert.Equal(expectedBookings, windows.OrderBy(window => window.StartsAt)
            .Select(window => window.BookedCount));
    }

    private static async Task<(Order Order, DailyMenu Menu, PickupWindow Window)>
        ReserveLastPortionAsync(
            CampusCanteenDbContext db,
            IntegrationTestData.OrderSeed seed,
            DateTimeOffset pickup)
    {
        var menu = await new EfDailyMenuRepository(db).GetByIdAsync(seed.MenuId)
            ?? throw new InvalidOperationException("Seeded daily menu was not found.");
        var window = await new EfPickupWindowRepository(db).GetByStartAsync(pickup)
            ?? throw new InvalidOperationException("Seeded pickup window was not found.");
        var line = OrderLine.Create(seed.EntryId, 1, 12.50m).Value;
        var order = Order.Create(
            seed.StudentId,
            seed.MenuId,
            menu.Date,
            window,
            [line],
            new ManualTimeProvider(IntegrationTestData.OrderNow),
            TimeZoneInfo.FindSystemTimeZoneById("Europe/Bucharest")).Value;

        Assert.True(menu.ReservePortions(seed.EntryId, 1).IsSuccess);
        Assert.True(window.Reserve().IsSuccess);
        return (order, menu, window);
    }
}
