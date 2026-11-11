namespace CampusCanteen.Api.Features.Orders.PrepareOrderReorder;

public sealed record PrepareOrderReorderResponse(
    Guid DailyMenuId,
    IReadOnlyList<PrepareOrderReorderLineResponse> Lines,
    IReadOnlyList<UnavailableOrderReorderLineResponse> UnavailableItems);

public sealed record PrepareOrderReorderLineResponse(
    Guid DailyMenuEntryId,
    Guid MenuItemId,
    string MenuItemName,
    int Quantity);

public sealed record UnavailableOrderReorderLineResponse(
    Guid MenuItemId,
    string MenuItemName,
    int RequestedQuantity,
    int AvailableStock,
    string Reason);
