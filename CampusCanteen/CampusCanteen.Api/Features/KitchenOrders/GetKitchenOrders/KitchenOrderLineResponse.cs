namespace CampusCanteen.Api.Features.KitchenOrders.GetKitchenOrders;

public sealed record KitchenOrderLineResponse(
    Guid DailyMenuEntryId,
    Guid MenuItemId,
    string Name,
    int Quantity,
    IReadOnlyList<string> Ingredients,
    IReadOnlyList<string> Allergens);
