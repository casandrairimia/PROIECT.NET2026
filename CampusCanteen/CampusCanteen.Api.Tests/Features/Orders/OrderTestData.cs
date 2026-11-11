using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Tests.Fakes;

namespace CampusCanteen.Api.Tests.Features.Orders;

internal static class OrderTestData
{
    public static readonly DateOnly Date = new(2026, 11, 2);
    public static readonly DateTimeOffset PlacedAt = new(2026, 11, 2, 9, 0, 0, TimeSpan.Zero);
    public static readonly DateTimeOffset BeforeDeadline = new(2026, 11, 2, 9, 30, 0, TimeSpan.Zero);
    public static readonly DateTimeOffset AtDeadline = new(2026, 11, 2, 10, 0, 0, TimeSpan.Zero);
    public const int InitialStock = 10;
    public const int OrderedQuantity = 2;

    public sealed record OrderSetup(Order Order, DailyMenu Menu, PickupWindow Window);

    // Stock and window booking are reserved like a real placement so cancellation can release them.
    public static OrderSetup CreatePlacedOrder(Guid studentId)
    {
        var item = MenuItem.Create("Soup", "Vegetable soup", 12.50m, ["Carrot"], []).Value;
        var menu = DailyMenu.Create(Date, new TimeOnly(10, 0)).Value;
        menu.AddEntry(DailyMenuEntry.Create(item.Id, InitialStock).Value);
        menu.Publish();
        var start = new DateTimeOffset(2026, 11, 2, 12, 0, 0, TimeSpan.Zero);
        var window = PickupWindow.Create(start, start.AddMinutes(15), 5).Value;
        var entryId = menu.Entries[0].Id;
        var order = Order.Create(studentId, menu.Id, menu.Date, window,
            [OrderLine.Create(entryId, OrderedQuantity, 12.50m).Value],
            new ManualTimeProvider(PlacedAt), TimeZoneInfo.Utc).Value;
        menu.ReservePortions(entryId, OrderedQuantity);
        window.Reserve();
        return new OrderSetup(order, menu, window);
    }
}
