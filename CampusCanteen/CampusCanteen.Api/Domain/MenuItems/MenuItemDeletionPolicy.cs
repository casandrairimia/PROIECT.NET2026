using CampusCanteen.Api.Domain.DailyMenus;

namespace CampusCanteen.Api.Domain.MenuItems;

public static class MenuItemDeletionPolicy
{
    public static void EnsureCanDelete(Guid menuItemId, IReadOnlyList<DailyMenu> dailyMenus)
    {
        ArgumentNullException.ThrowIfNull(dailyMenus);

        if (dailyMenus.Any(menu => menu.Entries.Any(entry => entry.MenuItemId == menuItemId)))
        {
            throw new InvalidOperationException(
                "Cannot delete a menu item referenced by a daily menu. Remove its menu entries first.");
        }
    }
}
