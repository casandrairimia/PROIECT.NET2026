namespace CampusCanteen.Api.Features.PickupWindows.SetPickupWindowCapacity;

public sealed record SetPickupWindowCapacityRequest(DateTimeOffset StartsAt, DateTimeOffset EndsAt, int Capacity);
