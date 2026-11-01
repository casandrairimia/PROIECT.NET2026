using CampusCanteen.Api.Domain.Orders;

namespace CampusCanteen.Api.Features.Reports.GetOrderReport;

public sealed record OrderReportLineData(
    Guid MenuItemId,
    string Title,
    int Quantity);

public sealed record OrderReportOrderData(
    DateOnly MenuDate,
    OrderStatus Status,
    decimal TotalPrice,
    IReadOnlyList<OrderReportLineData> Lines);

public sealed record OrderReportItemData(
    Guid MenuItemId,
    string Title,
    long Quantity);

public sealed record OrderReportData(
    DateOnly From,
    DateOnly To,
    int TotalOrders,
    IReadOnlyDictionary<string, int> OrdersByStatus,
    decimal TotalValue,
    IReadOnlyList<OrderReportItemData> PortionsByMenuItem,
    IReadOnlyList<OrderReportItemData> MostOrderedItems);

public static class OrderReportCalculator
{
    public static OrderReportData Calculate(
        DateOnly from,
        DateOnly to,
        IReadOnlyCollection<OrderReportOrderData> orders)
    {
        ArgumentNullException.ThrowIfNull(orders);

        var matchingOrders = orders
            .Where(order => order.MenuDate >= from && order.MenuDate <= to)
            .ToArray();

        var ordersByStatus = Enum.GetValues<OrderStatus>()
            .ToDictionary(
                status => status.ToString(),
                status => matchingOrders.Count(order => order.Status == status));

        var includedOrders = matchingOrders
            .Where(order => order.Status != OrderStatus.Cancelled)
            .ToArray();

        var portionsByMenuItem = includedOrders
            .SelectMany(order => order.Lines)
            .GroupBy(line => line.MenuItemId)
            .Select(group => new OrderReportItemData(
                group.Key,
                group.First().Title,
                group.Sum(line => (long)line.Quantity)))
            .OrderByDescending(item => item.Quantity)
            .ThenBy(item => item.Title, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.MenuItemId)
            .ToArray();

        var mostOrderedItems = portionsByMenuItem.Length == 0
            ? Array.Empty<OrderReportItemData>()
            : portionsByMenuItem
                .Where(item => item.Quantity == portionsByMenuItem[0].Quantity)
                .ToArray();

        return new OrderReportData(
            from,
            to,
            matchingOrders.Length,
            ordersByStatus,
            includedOrders.Sum(order => order.TotalPrice),
            portionsByMenuItem,
            mostOrderedItems);
    }
}