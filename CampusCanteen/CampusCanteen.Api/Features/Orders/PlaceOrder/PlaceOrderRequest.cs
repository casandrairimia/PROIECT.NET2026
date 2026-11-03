namespace CampusCanteen.Api.Features.Orders.PlaceOrder;

public record PlaceOrderRequest(
    Guid StudentId,
    Guid DailyMenuId,
    DateTimeOffset PickupStartsAt,
    DateTimeOffset PickupEndsAt,
    List<PlaceOrderLineRequest> Lines);

public record PlaceOrderLineRequest(
    Guid DailyMenuEntryId,
    int Quantity);