using System.Collections.ObjectModel;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Domain.Orders;

namespace CampusCanteen.Api.Common.KitchenOrders;

public sealed class KitchenOrderMenuLookup(
    IDailyMenuRepository dailyMenus,
    IMenuItemRepository menuItems)
{
    public async Task<Result<IReadOnlyDictionary<Guid, KitchenMenuItem>>> ResolveAsync(
        IReadOnlyList<Order> orders, CancellationToken cancellationToken)
    {
        var result = new Dictionary<Guid, KitchenMenuItem>();
        if (orders.Count == 0)
            return Success(result);

        var catalog = (await menuItems.GetAllAsync(cancellationToken)).ToDictionary(item => item.Id);
        foreach (var group in orders.GroupBy(order => order.DailyMenuId))
        {
            var menu = await dailyMenus.GetByIdAsync(group.Key, cancellationToken);
            if (menu is null)
                return Failure("KitchenOrder.MenuMissing", "A daily menu referenced by an order is unavailable.");

            var entries = menu.Entries.ToDictionary(entry => entry.Id);
            foreach (var line in group.SelectMany(order => order.Lines))
            {
                if (!entries.TryGetValue(line.DailyMenuEntryId, out var entry))
                    return Failure("KitchenOrder.EntryMissing", "A menu entry referenced by an order is unavailable.");
                if (!catalog.TryGetValue(entry.MenuItemId, out var item))
                    return Failure("KitchenOrder.MenuItemMissing", "A dish referenced by an order is unavailable.");

                result[line.DailyMenuEntryId] = new KitchenMenuItem(
                    item.Id, item.Name,
                    Array.AsReadOnly(item.Ingredients.ToArray()),
                    Array.AsReadOnly(item.Allergens.ToArray()));
            }
        }

        return Success(result);
    }

    private static Result<IReadOnlyDictionary<Guid, KitchenMenuItem>> Success(
        Dictionary<Guid, KitchenMenuItem> items) =>
        Result<IReadOnlyDictionary<Guid, KitchenMenuItem>>.Success(
            new ReadOnlyDictionary<Guid, KitchenMenuItem>(items));

    private static Result<IReadOnlyDictionary<Guid, KitchenMenuItem>> Failure(string code, string message) =>
        Result<IReadOnlyDictionary<Guid, KitchenMenuItem>>.Failure(Error.Conflict(code, message));
}
