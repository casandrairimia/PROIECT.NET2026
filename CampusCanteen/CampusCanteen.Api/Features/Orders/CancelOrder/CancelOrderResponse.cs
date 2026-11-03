namespace CampusCanteen.Api.Features.Orders.CancelOrder;

public record CancelOrderResponse(
    Guid OrderId,
    string Status);