namespace CampusCanteen.Api.Features.KitchenOrders.PickupCode;

public sealed record PickupCodeRequest(string Code);
public sealed record PickupCodeLine(string Name, int Quantity);
public sealed record PickupCodeSummary(
    string OrderReference,
    DateTimeOffset PickupStartsAt,
    DateTimeOffset PickupEndsAt,
    string Status,
    decimal TotalPrice,
    IReadOnlyList<PickupCodeLine> Items);
