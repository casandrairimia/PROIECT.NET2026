using CampusCanteen.Api.Domain.Orders;

namespace CampusCanteen.Api.Features.KitchenOrders.GetKitchenOrders;

public sealed record KitchenOrderResponse(
    Guid Id,
    Guid StudentId,
    OrderStatus Status,
    DateTimeOffset PlacedAt,
    IReadOnlyList<KitchenOrderLineResponse> Lines);
