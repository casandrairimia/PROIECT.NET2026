namespace CampusCanteen.Api.Features.Orders.PlaceOrder;

public record PlaceOrderCommand(Guid  StudentId, Guid DailyMenuId, DateTimeOffset PickupStartsAt,
    DateTimeOffset PickupEndsAt,
    List<PlaceOrderLineRequest?>? Lines,
    string? AllergenConfirmation = null, 
    string? IdempotencyKey = null);