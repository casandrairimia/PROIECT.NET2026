namespace CampusCanteen.Api.Features.Orders.PlaceOrder;

public record PlaceOrderRequest(
    Guid DailyMenuId,
    DateTimeOffset PickupStartsAt,
    DateTimeOffset PickupEndsAt,
    List<PlaceOrderLineRequest?>? Lines,
    string? AllergenConfirmation = null);

public record PlaceOrderLineRequest(
    Guid DailyMenuEntryId,
    int Quantity);
