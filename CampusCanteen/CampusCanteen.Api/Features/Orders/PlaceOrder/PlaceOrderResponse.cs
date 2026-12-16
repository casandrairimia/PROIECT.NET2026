namespace CampusCanteen.Api.Features.Orders.PlaceOrder;

public record PlaceOrderResponse(Guid OrderId, string? PickupCode);
