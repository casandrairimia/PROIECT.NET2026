namespace CampusCanteen.Api.Features.KitchenOrders.GetKitchenPortionsSummary;

public sealed record KitchenPortionsResponse(Guid MenuItemId, string Name, long Portions);
