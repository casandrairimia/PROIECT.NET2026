using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;

namespace CampusCanteen.Api.Infrastructure;

// Synthetic fixtures for the Person 5 Postman collection; opt-in in Development only.
public static class DevelopmentSeedData
{
    public static readonly Guid MenuItemId = Guid.Parse("11111111-1111-4111-8111-111111111111");
    public static readonly Guid ReferencedMenuItemId = Guid.Parse("22222222-2222-4222-8222-222222222222");
    public static readonly Guid DailyMenuId = Guid.Parse("33333333-3333-4333-8333-333333333333");

    public static void AddPostmanFixtures(IMenuItemRepository items, IDailyMenuRepository menus)
    {
        items.Add(new MenuItem(MenuItemId, "Postman soup", "Synthetic unreferenced dish", 12m));
        items.Add(new MenuItem(ReferencedMenuItemId, "Postman rice", "Synthetic referenced dish", 10m));

        var menu = new DailyMenu(DailyMenuId, new DateOnly(2026, 10, 21), new TimeOnly(10, 0));
        menu.AddEntry(new DailyMenuEntry(
            Guid.Parse("44444444-4444-4444-8444-444444444444"), ReferencedMenuItemId, 10));
        menus.Add(menu);
    }
}
