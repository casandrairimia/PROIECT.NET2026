namespace CampusCanteen.Api.Features.PickupWindows.SetPickupWindowCapacity;

public sealed record SetPickupWindowCapacityResponse(
    Guid Id,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    int Capacity,
    int BookedCount,
    int AvailableSeats);
