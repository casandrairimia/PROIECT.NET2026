using CampusCanteen.Api.Domain.Orders;

namespace CampusCanteen.Api.Features.Orders.GetOrders;

public record GetOrdersQuery(Guid StudentId, OrderStatus? Status = null, int Page = 1, int PageSize=10);