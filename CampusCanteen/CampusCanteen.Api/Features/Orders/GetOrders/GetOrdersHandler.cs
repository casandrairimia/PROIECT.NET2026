using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.Orders;

namespace CampusCanteen.Api.Features.Orders.GetOrders;

public class GetOrdersHandler(IOrderRepository repository, TimeProvider? timeProvider = null) : IQueryHandler<GetOrdersQuery,Result<GetOrdersResponse>>
{
    
    
    public async Task<Result<GetOrdersResponse>> HandleAsync(GetOrdersQuery query, CancellationToken cancellationToken = default)
    {
        if (query.Page < 1 || query.PageSize < 1 || query.PageSize > 100
            || (long)(query.Page - 1) * query.PageSize > int.MaxValue)
        {
            return Result<GetOrdersResponse>.Failure(Error.Validation(
                "Order.InvalidPagination", "Page must be positive and PageSize must be between 1 and 100; the offset must fit in an integer."));
        }

        if (query.Status.HasValue && !Enum.IsDefined(query.Status.Value))
        {
            return Result<GetOrdersResponse>.Failure(Error.Validation(
                "Order.InvalidStatus", "The order status is invalid."));
        }

        var result = await repository.GetOrdersByStudentIdAsync(
            query.StudentId, query.Status, query.Page, query.PageSize, cancellationToken);
        if (result.IsFailure)
        {
            return Result<GetOrdersResponse>.Failure(result.Error);
        }

        var orders = result.Value.Orders;
        var entryIds = orders.SelectMany(order => order.Lines)
            .Select(line => line.DailyMenuEntryId).Distinct().ToArray();
        var menuItems = await repository.GetOrderedMenuItemsAsync(entryIds, cancellationToken);
        
        var items = orders.Select(order => new GetOrderResponse(
            order.Id,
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
        )).ToList();
        
        var response = new GetOrdersResponse(
            query.StudentId,
            items,
            result.Value.TotalCount,
            query.Page,
            query.PageSize);

        return Result<GetOrdersResponse>.Success(response);
        
    }
}
