using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.Orders;

namespace CampusCanteen.Api.Features.Orders.GetOrders;

public class GetOrderHandler(IOrderRepository repository, TimeProvider? timeProvider = null) : IQueryHandler<GetOrderQuery, Result<GetOrderResponse>>
{
    public async Task<Result<GetOrderResponse>> HandleAsync(GetOrderQuery query, CancellationToken cancellationToken = default)
    {
        var result = await repository.GetByIdAsync(query.OrderId, cancellationToken);
        if (result.IsFailure)
        {
            return Result<GetOrderResponse>.Failure(Error.NotFound("Order.NotFound", "Comanda nu există."));
        }
        var order = result.Value;
        // Another student's order is reported as missing so its existence is not revealed.
        if (order is null || order.StudentId != query.StudentId)
        {
            return Result<GetOrderResponse>.Failure(
                Error.NotFound("Order.NotFound", "Comanda nu există."));
        }
        var menuItems = await repository.GetOrderedMenuItemsAsync(
            order.Lines.Select(line => line.DailyMenuEntryId).ToArray(), cancellationToken);
        var response = new GetOrderResponse(order.Id,
            order.StudentId,
            order.DailyMenuId,
            order.MenuDate,
            order.PickupWindow.StartsAt,
            order.PickupWindow.EndsAt,
            order.PlacedAt,
            order.Status.ToString(),
            order.TotalPrice,
            order.Lines.Select(line => new GetOrderLineResponse(
                line.DailyMenuEntryId,
                line.Quantity,
                line.UnitPrice,
                menuItems.GetValueOrDefault(line.DailyMenuEntryId)?.Title,
                menuItems.GetValueOrDefault(line.DailyMenuEntryId)?.MenuItemId)).ToList(),
            order.Status is OrderStatus.Placed or OrderStatus.Ready &&
                order.PickupWindow.StartsAt <= (timeProvider ?? TimeProvider.System).GetUtcNow() &&
                order.PickupWindow.EndsAt > (timeProvider ?? TimeProvider.System).GetUtcNow()
                    ? order.PickupCode : null
        );
        return Result<GetOrderResponse>.Success(response);
    }
}
