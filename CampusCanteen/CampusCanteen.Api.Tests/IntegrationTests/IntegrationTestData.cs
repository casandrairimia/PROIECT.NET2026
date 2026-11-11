using System.Net.Http.Headers;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Infrastructure.Persistence.Configurations;
using CampusCanteen.Api.Infrastructure.Auth;
using CampusCanteen.Api.Tests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace CampusCanteen.Api.Tests.IntegrationTests;

internal sealed record ValidationProblemBody(int Status, Dictionary<string, string[]> Errors);

internal static class IntegrationTestData
{
    public static readonly DateTimeOffset OrderNow = new(2026, 11, 3, 7, 0, 0, TimeSpan.Zero);
    public sealed record OrderSeed(Guid StudentId, Guid MenuId, Guid EntryId, DateTimeOffset Pickup);

    // Signed with the API's key but the system clock: JWT lifetime is checked against real time,
    // while order tests freeze the API clock on a past date.
    public static void AuthenticateAs(SqliteWebApplicationFactory factory, HttpClient client, Guid studentId)
    {
        var security = new StudentLoginSecurity(new PasswordHasher<string>(), TimeProvider.System,
            factory.Services.GetRequiredService<SigningCredentials>());
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", security.IssueAccessToken(studentId));
    }

    public static async Task<OrderSeed> SeedOrderingDataAsync(
        SqliteWebApplicationFactory factory, int stock = 5, int capacity = 5,
        bool published = true, int bookings = 0, int minute = 0)
    {
        var item = await SeedMenuItemAsync(factory);
        var menu = await SeedDailyMenuAsync(factory, new DateOnly(2026, 11, 3), (item.Id, stock));
        if (published)
        {
            var db = factory.CreateScopedService<CampusCanteenDbContext>();
            var tracked = await db.DailyMenus.Include(m => m.Entries).SingleAsync(m => m.Id == menu.Id);
            tracked.Publish();
            await db.SaveChangesAsync();
        }
        var pickup = OrderNow.AddHours(3).AddMinutes(minute);
        await SeedPickupWindowAsync(factory, pickup, capacity, bookings);
        return new(Guid.NewGuid(), menu.Id, menu.Entries.Single().Id, pickup);
    }

    public static async Task<Order> SeedOrderAsync(SqliteWebApplicationFactory factory,
        OrderSeed seed, DateTimeOffset? placedAt = null, OrderStatus status = OrderStatus.Placed)
    {
        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        var menu = await db.DailyMenus.Include(m => m.Entries).SingleAsync(m => m.Id == seed.MenuId);
        var window = await db.PickupWindows.SingleAsync(w => w.StartsAt == seed.Pickup);
        var clock = new Fakes.ManualTimeProvider(placedAt ?? OrderNow);
        var order = Order.Create(seed.StudentId, menu.Id, menu.Date, window,
            [OrderLine.Create(seed.EntryId, 2, 12.50m).Value], clock,
            TimeZoneInfo.FindSystemTimeZoneById("Europe/Bucharest")).Value;
        menu.ReservePortions(seed.EntryId, 2);
        window.Reserve();
        if (status == OrderStatus.Cancelled)
        {
            order.Cancel(clock);
            menu.ReleasePortions(seed.EntryId, 2);
            window.Release();
        }
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        return order;
    }

    public static async Task<object> ReadOrderStateAsync(SqliteWebApplicationFactory factory)
    {
        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        return new
        {
            Orders = await db.Orders.AsNoTracking().Include(o => o.Lines).Include(o => o.PickupWindow).ToListAsync(),
            Menus = await db.DailyMenus.AsNoTracking().Include(m => m.Entries).ToListAsync(),
            Windows = await db.PickupWindows.AsNoTracking().ToListAsync()
        };
    }

    public static readonly TimeOnly Cutoff = new(10, 0);

    public static async Task<MenuItem> SeedMenuItemAsync(
        SqliteWebApplicationFactory factory, string title = "Soup", decimal price = 12.50m)
    {
        var item = MenuItem.Create(title, "Vegetable soup", price, ["Carrot", "Potato"], ["Celery"]).Value;
        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        db.MenuItems.Add(item);
        await db.SaveChangesAsync();
        return item;
    }

    public static async Task<DailyMenu> SeedDailyMenuAsync(
        SqliteWebApplicationFactory factory, DateOnly date, params (Guid MenuItemId, int Stock)[] entries)
    {
        var menu = DailyMenu.Create(date, Cutoff).Value;
        foreach (var (menuItemId, stock) in entries)
            menu.AddEntry(DailyMenuEntry.Create(menuItemId, stock).Value);

        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        db.DailyMenus.Add(menu);
        await db.SaveChangesAsync();
        return menu;
    }

    public static Task<List<MenuItem>> ReadMenuItemsAsync(SqliteWebApplicationFactory factory) =>
        factory.CreateScopedService<CampusCanteenDbContext>().MenuItems
            .AsNoTracking()
            .ToListAsync();

    public static Task<List<DailyMenu>> ReadDailyMenusAsync(SqliteWebApplicationFactory factory) =>
        factory.CreateScopedService<CampusCanteenDbContext>().DailyMenus
            .AsNoTracking()
            .Include(menu => menu.Entries)
            .ToListAsync();

    public static Task<int> CountDailyMenuEntriesAsync(SqliteWebApplicationFactory factory) =>
        factory.CreateScopedService<CampusCanteenDbContext>().Set<DailyMenuEntry>().CountAsync();

    public static async Task<PickupWindow> SeedPickupWindowAsync(
        SqliteWebApplicationFactory factory, DateTimeOffset startsAt, int capacity, int bookings = 0)
    {
        var window = PickupWindow.Create(startsAt, startsAt.AddMinutes(15), capacity).Value;
        for (var i = 0; i < bookings; i++)
            window.Reserve();

        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        db.PickupWindows.Add(window);
        // The UTC shadow column is normally filled by EfPickupWindowRepository.AddAsync.
        db.Entry(window).Property(PickupWindowConfiguration.StartsAtUtcTicks).CurrentValue = startsAt.UtcTicks;
        await db.SaveChangesAsync();
        return window;
    }

    public static Task<List<PickupWindow>> ReadPickupWindowsAsync(SqliteWebApplicationFactory factory) =>
        factory.CreateScopedService<CampusCanteenDbContext>().PickupWindows
            .AsNoTracking()
            .ToListAsync();
}
