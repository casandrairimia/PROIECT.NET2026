namespace CampusCanteen.Api.Common.KitchenOrders;

public sealed record KitchenMenuItem(
    Guid MenuItemId,
    string Name,
    IReadOnlyList<string> Ingredients,
    IReadOnlyList<string> Allergens);
