using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.KitchenOrders;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.Orders;

namespace CampusCanteen.Api.Features.KitchenOrders.GetKitchenOrders;

public sealed class GetKitchenOrdersHandler(
    IPickupWindowRepository windows,
    IOrderReadRepository orders,
    KitchenOrderMenuLookup menuLookup)
    : IQueryHandler<GetKitchenOrdersQuery, Result<GetKitchenOrdersResponse>>
{
    public async Task<Result<GetKitchenOrdersResponse>> HandleAsync(
        GetKitchenOrdersQuery query, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (query.StartsAt == default)
            return Result<GetKitchenOrdersResponse>.Failure(
                Error.Validation("PickupWindow.StartRequired", "Pickup window start is required."));

        var window = await windows.GetByStartAsync(query.StartsAt, cancellationToken);
        if (window is null)
            return Result<GetKitchenOrdersResponse>.Failure(
                Error.NotFound("PickupWindow.NotFound", "Pickup window not found."));

        var stored = await orders.GetByPickupWindowAsync(window.Id, cancellationToken);
        var dishes = await menuLookup.ResolveAsync(stored, cancellationToken);
        if (dishes.IsFailure)
            return Result<GetKitchenOrdersResponse>.Failure(dishes.Error);

        var response = stored
            .OrderBy(order => order.PlacedAt)
            .ThenBy(order => order.Id)
            .Select(order => new KitchenOrderResponse(
                order.Id, order.StudentId, order.Status, order.PlacedAt,
                Array.AsReadOnly(order.Lines.Select(line =>
                {
                    var dish = dishes.Value[line.DailyMenuEntryId];
                    return new KitchenOrderLineResponse(
                        line.DailyMenuEntryId, dish.MenuItemId, dish.Name, line.Quantity,
                        dish.Ingredients, dish.Allergens);
                }).ToArray())))
            .ToArray();

        return Result<GetKitchenOrdersResponse>.Success(new GetKitchenOrdersResponse(
            window.Id, window.StartsAt, window.EndsAt, Array.AsReadOnly(response)));
    }
}
