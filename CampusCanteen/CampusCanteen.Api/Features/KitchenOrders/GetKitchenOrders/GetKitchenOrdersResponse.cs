namespace CampusCanteen.Api.Features.KitchenOrders.GetKitchenOrders;

public sealed record GetKitchenOrdersResponse(
    Guid PickupWindowId,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    IReadOnlyList<KitchenOrderResponse> Orders);
