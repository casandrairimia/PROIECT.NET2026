namespace CampusCanteen.Api.Features.Orders.PrepareOrderReorder;

public sealed record PrepareOrderReorderQuery(
    Guid StudentId,
    Guid OrderId,
    Guid DailyMenuId);
