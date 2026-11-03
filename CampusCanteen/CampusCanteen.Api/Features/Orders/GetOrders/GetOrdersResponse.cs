namespace CampusCanteen.Api.Features.Orders.GetOrders;

public record GetOrdersResponse(
    Guid StudentId,
    IReadOnlyList<GetOrderResponse> Orders,
    int TotalCount,
    int Page,
    int PageSize
    );
