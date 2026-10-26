using CampusCanteen.Api.Domain.DailyMenus;

namespace CampusCanteen.Api.Domain.MenuItems;

using CampusCanteen.Api.Domain.Common;

public static class MenuItemDeletionPolicy
{
    public static Result<bool> EnsureCanDelete(Guid menuItemId, IReadOnlyList<DailyMenu> dailyMenus)
    {
        if (dailyMenus is null)
            return Result<bool>.Failure(Error.Validation("MenuItem.NullDailyMenus", "Daily menus are required."));

        if (dailyMenus.Any(menu => menu.Entries.Any(entry => entry.MenuItemId == menuItemId)))
        {
            return Result<bool>.Failure(Error.Conflict("MenuItem.ReferencedByDailyMenu",
                "Cannot delete a menu item referenced by a daily menu. Remove its menu entries first."));
        }
        return Result<bool>.Success(true);
    }
}
