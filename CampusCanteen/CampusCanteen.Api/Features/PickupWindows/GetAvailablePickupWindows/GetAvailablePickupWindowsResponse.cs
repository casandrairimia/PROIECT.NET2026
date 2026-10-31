namespace CampusCanteen.Api.Features.PickupWindows.GetAvailablePickupWindows;

public sealed record GetAvailablePickupWindowsResponse(
    Guid Id,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    int Capacity,
    int AvailableSeats,
    bool IsAvailable);
