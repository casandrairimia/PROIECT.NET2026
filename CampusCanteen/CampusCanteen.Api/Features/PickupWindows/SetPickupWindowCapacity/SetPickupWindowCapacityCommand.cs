namespace CampusCanteen.Api.Features.PickupWindows.SetPickupWindowCapacity;

public sealed record SetPickupWindowCapacityCommand(DateTimeOffset StartsAt, DateTimeOffset EndsAt, int Capacity);
