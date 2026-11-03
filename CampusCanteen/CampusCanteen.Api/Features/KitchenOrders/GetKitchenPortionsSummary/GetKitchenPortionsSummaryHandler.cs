using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.KitchenOrders;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.Orders;

namespace CampusCanteen.Api.Features.KitchenOrders.GetKitchenPortionsSummary;

public sealed class GetKitchenPortionsSummaryHandler(
    IPickupWindowRepository windows,
    IOrderReadRepository orders,
    KitchenOrderMenuLookup menuLookup)
    : IQueryHandler<GetKitchenPortionsSummaryQuery, Result<GetKitchenPortionsSummaryResponse>>
{
    public async Task<Result<GetKitchenPortionsSummaryResponse>> HandleAsync(
        GetKitchenPortionsSummaryQuery query, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (query.StartsAt == default)
            return Result<GetKitchenPortionsSummaryResponse>.Failure(
                Error.Validation("PickupWindow.StartRequired", "Pickup window start is required."));

        var window = await windows.GetByStartAsync(query.StartsAt, cancellationToken);
        if (window is null)
            return Result<GetKitchenPortionsSummaryResponse>.Failure(
                Error.NotFound("PickupWindow.NotFound", "Pickup window not found."));

        var stored = await orders.GetByPickupWindowAsync(window.Id, cancellationToken);
        var included = stored.Where(order => order.Status != OrderStatus.Cancelled).ToArray();
        var dishes = await menuLookup.ResolveAsync(included, cancellationToken);
        if (dishes.IsFailure)
            return Result<GetKitchenPortionsSummaryResponse>.Failure(dishes.Error);

        var items = included.SelectMany(order => order.Lines)
            .GroupBy(line => dishes.Value[line.DailyMenuEntryId].MenuItemId)
            .Select(group => new KitchenPortionsResponse(
                group.Key,
                dishes.Value[group.First().DailyMenuEntryId].Name,
                group.Sum(line => (long)line.Quantity)))
            .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.MenuItemId)
            .ToArray();

        return Result<GetKitchenPortionsSummaryResponse>.Success(new GetKitchenPortionsSummaryResponse(
            window.Id, window.StartsAt, window.EndsAt, Array.AsReadOnly(items)));
    }
}
