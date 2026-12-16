using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Infrastructure.Repositories;
using CampusCanteen.Api.Domain.StudentProfiles;
using CampusCanteen.Api.Tests.Fakes;
using CampusCanteen.Api.Tests.IntegrationTests;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CampusCanteen.Api.Tests.Infrastructure;

public sealed class NotificationTransactionTests
{
    [Fact]
    public async Task Given_PreviousSchemaWithOrders_When_Migrating_Then_PreservesOrdersAndCreatesEmptyNotificationsTable()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        await IntegrationTestData.SeedOrderAsync(factory, seed);
        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        var orderBefore = await db.Orders.AsNoTracking().Include(value => value.Lines)
            .Include(value => value.PickupWindow).SingleAsync();
        var menusBefore = await db.DailyMenus.AsNoTracking().Include(value => value.Entries).ToListAsync();
        var windowsBefore = await db.PickupWindows.AsNoTracking().ToListAsync();
        // Return this private test database to the exact schema deployed before notifications.
        await db.GetService<IMigrator>().MigrateAsync("20261122141450_AddSyntheticDemandObservations");

        await db.Database.MigrateAsync();

        var migratedDb = factory.CreateScopedService<CampusCanteenDbContext>();
        var orderAfter = await migratedDb.Orders.AsNoTracking().Include(value => value.Lines)
            .Include(value => value.PickupWindow).SingleAsync();
        orderAfter.Should().BeEquivalentTo(orderBefore, options => options.Excluding(order => order.PickupCode));
        orderAfter.PickupCode.Should().BeNull();
        (await migratedDb.DailyMenus.AsNoTracking().Include(value => value.Entries).ToListAsync()).Should().BeEquivalentTo(menusBefore);
        (await migratedDb.PickupWindows.AsNoTracking().ToListAsync()).Should().BeEquivalentTo(windowsBefore);
        (await factory.CreateScopedService<CampusCanteenDbContext>().OrderNotifications.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Given_NotificationInsertFailure_When_Placing_Then_RollsBackOrderStockAndNotification()
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(IntegrationTestData.OrderNow));
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        IntegrationTestData.AuthenticateAs(factory, client, seed.StudentId);
        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER RejectNotification BEFORE INSERT ON OrderNotifications BEGIN SELECT RAISE(ABORT, 'Test insertion failure'); END;");
        var before = await IntegrationTestData.ReadOrderStateAsync(factory);
        var request = new PlaceOrderRequest(seed.MenuId, seed.Pickup, seed.Pickup.AddMinutes(15), [new(seed.EntryId, 2)]);

        using var response = await client.PostAsJsonAsync("/api/v1/orders", request);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await IntegrationTestData.ReadOrderStateAsync(factory)).Should().BeEquivalentTo(before);
        (await factory.CreateScopedService<CampusCanteenDbContext>().OrderNotifications.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Given_StaleOrder_When_SavingStatus_Then_StoresOnlyWinnersNotification()
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(IntegrationTestData.OrderNow));
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        var order = await IntegrationTestData.SeedOrderAsync(factory, seed);
        var firstDb = factory.CreateScopedService<CampusCanteenDbContext>();
        var secondDb = factory.CreateScopedService<CampusCanteenDbContext>();
        var firstRepo = new EfOrderRepository(firstDb);
        var secondRepo = new EfOrderRepository(secondDb);
        var first = (await firstRepo.GetByIdForUpdateAsync(order.Id)).Value!;
        var second = (await secondRepo.GetByIdForUpdateAsync(order.Id)).Value!;
        _ = first.MarkPickedUp().Value;
        _ = second.MarkNoShow(new ManualTimeProvider(seed.Pickup.AddMinutes(15))).Value;
        (await firstRepo.SaveChangesAsync()).IsSuccess.Should().BeTrue();

        var rejected = await secondRepo.SaveChangesAsync();

        rejected.IsFailure.Should().BeTrue();
        var notifications = await factory.CreateScopedService<CampusCanteenDbContext>().OrderNotifications.AsNoTracking().ToListAsync();
        notifications.Should().HaveCount(2);
        notifications.Should().ContainSingle(value => value.Status == CampusCanteen.Api.Domain.Orders.OrderStatus.PickedUp);
        notifications.Should().NotContain(value => value.Status == CampusCanteen.Api.Domain.Orders.OrderStatus.NoShow);
        secondDb.ChangeTracker.Entries().Should().BeEmpty();
    }

    [Fact]
    public async Task Given_DisabledPreferenceAfterCreation_When_StatusChanges_Then_KeepsOldNotificationWithoutAddingAnother()
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(IntegrationTestData.OrderNow));
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        var order = await IntegrationTestData.SeedOrderAsync(factory, seed);
        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        db.StudentProfiles.Add(StudentProfile.Create(seed.StudentId,
            new StudentProfileData("Ana", null, false, false, false, false, [])).Value);
        await db.SaveChangesAsync();
        var repo = new EfOrderRepository(db);
        var tracked = (await repo.GetByIdForUpdateAsync(order.Id)).Value!;
        _ = tracked.MarkPickedUp().Value;

        var saved = await repo.SaveChangesAsync();

        saved.IsSuccess.Should().BeTrue();
        var notifications = await factory.CreateScopedService<CampusCanteenDbContext>().OrderNotifications.AsNoTracking().ToListAsync();
        notifications.Should().ContainSingle().Which.Status.Should().Be(CampusCanteen.Api.Domain.Orders.OrderStatus.Placed);
    }
}
