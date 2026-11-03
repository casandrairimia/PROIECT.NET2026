using CampusCanteen.Api.Common.KitchenOrders;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Tests.Fakes;

namespace CampusCanteen.Api.Tests.Features.KitchenOrders;

internal static class KitchenOrderTestData
{
    public static readonly DateOnly Date = new(2026, 11, 2);
    public static readonly DateTimeOffset StartsAt = new(2026, 11, 2, 12, 0, 0, TimeSpan.Zero);

    public static MenuItem CreateItem(string name = "Soup") =>
        MenuItem.Create(name, "Preparation details", 12m, ["Vegetables"], ["Celery"]).Value;

    public static DailyMenu CreateMenu(params MenuItem[] items)
    {
        var menu = DailyMenu.Create(Date, new TimeOnly(10, 0)).Value;
        foreach (var item in items)
            menu.AddEntry(DailyMenuEntry.Create(item.Id, 100).Value);
        return menu;
    }

    public static PickupWindow CreateWindow(int minute = 0)
    {
        var start = StartsAt.AddMinutes(minute);
        return PickupWindow.Create(start, start.AddMinutes(15), 20).Value;
    }

    public static Order CreateOrder(
        DailyMenu menu,
        PickupWindow window,
        OrderStatus status = OrderStatus.Placed,
        int minute = 0,
        params (Guid EntryId, int Quantity)[] lines)
    {
        var values = lines.Length == 0 ? [(menu.Entries[0].Id, 1)] : lines;
        var orderLines = values.Select(value => OrderLine.Create(value.Item1, value.Item2, 12m).Value);
        var clock = new ManualTimeProvider(new DateTimeOffset(2026, 11, 2, 9, minute, 0, TimeSpan.Zero));
        var order = Order.Create(Guid.NewGuid(), menu.Id, menu.Date, window,
            orderLines, clock, TimeZoneInfo.Utc).Value;
        switch (status)
        {
            case OrderStatus.Cancelled:
                order.Cancel(clock);
                break;
            case OrderStatus.PickedUp:
                order.MarkPickedUp();
                break;
            case OrderStatus.NoShow:
                order.MarkNoShow(new ManualTimeProvider(window.EndsAt));
                break;
        }
        return order;
    }

    public static KitchenOrderMenuLookup Lookup(DailyMenu[] menus, params MenuItem[] items) =>
        new(new FakeDailyMenuRepository(menus), new FakeMenuItemRepository(items));
}
