using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Tests.IntegrationTests;

internal sealed record ValidationProblemBody(int Status, Dictionary<string, string[]> Errors);

internal static class IntegrationTestData
{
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
}
