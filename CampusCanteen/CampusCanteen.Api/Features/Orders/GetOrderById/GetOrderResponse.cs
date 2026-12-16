using CampusCanteen.Api.Domain.Orders;

namespace CampusCanteen.Api.Features.Orders.GetOrders;

public record GetOrderResponse ( 
    Guid OrderId,
    Guid StudentId,
    Guid DailyMenuId,
    DateOnly MenuDate,
    DateTimeOffset PickupStartsAt,
    DateTimeOffset PickupEndsAt,
    DateTimeOffset PlacedAt,
    string Status,
    decimal TotalPrice,
    IEnumerable<GetOrderLineResponse> Lines
    );
public sealed record GetOrderLineResponse(
    Guid DailyMenuEntryId,
    int Quantity,
    decimal UnitPrice,
    string? MenuItemName = null,
    Guid? MenuItemId = null);
