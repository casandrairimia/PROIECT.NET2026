namespace CampusCanteen.Api.Features.Orders.CancelOrder;

public record CancelOrderCommand(Guid OrderId, Guid StudentId);
