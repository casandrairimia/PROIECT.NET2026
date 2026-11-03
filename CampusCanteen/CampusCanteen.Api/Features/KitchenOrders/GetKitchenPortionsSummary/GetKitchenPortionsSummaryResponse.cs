namespace CampusCanteen.Api.Features.KitchenOrders.GetKitchenPortionsSummary;

public sealed record GetKitchenPortionsSummaryResponse(
    Guid PickupWindowId,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    IReadOnlyList<KitchenPortionsResponse> Items);
