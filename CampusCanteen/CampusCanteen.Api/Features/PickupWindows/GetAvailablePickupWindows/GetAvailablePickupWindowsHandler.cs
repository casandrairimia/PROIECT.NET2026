using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.Orders;

namespace CampusCanteen.Api.Features.PickupWindows.GetAvailablePickupWindows;

// Read-only snapshot: a free seat shown here is not held; placing an order must reserve it again.
public sealed class GetAvailablePickupWindowsHandler(IPickupWindowRepository repository)
    : IQueryHandler<GetAvailablePickupWindowsQuery, Result<GetAvailablePickupWindowsListResponse>>
{
    public async Task<Result<GetAvailablePickupWindowsListResponse>> HandleAsync(
        GetAvailablePickupWindowsQuery query,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var windows = await repository.GetByDateAsync(query.Date, cancellationToken);

        var response = windows
            .OrderBy(w => w.StartsAt)
            .Select(w => new GetAvailablePickupWindowsResponse(
                w.Id,
                w.StartsAt,
                w.EndsAt,
                w.Capacity,
                w.AvailableSeats,
                w.AvailableSeats > 0))
            .ToArray();

        return Result<GetAvailablePickupWindowsListResponse>.Success(
            new GetAvailablePickupWindowsListResponse(Array.AsReadOnly(response)));
    }
}
