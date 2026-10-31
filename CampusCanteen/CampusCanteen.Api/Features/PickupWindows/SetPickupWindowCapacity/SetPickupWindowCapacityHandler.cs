using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.Orders;

namespace CampusCanteen.Api.Features.PickupWindows.SetPickupWindowCapacity;

public sealed class SetPickupWindowCapacityHandler(IPickupWindowRepository repository)
    : ICommandHandler<SetPickupWindowCapacityCommand, Result<SetPickupWindowCapacityResponse>>
{
    public async Task<Result<SetPickupWindowCapacityResponse>> HandleAsync(
        SetPickupWindowCapacityCommand command,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Validates duration, start alignment and capacity before either the new or the existing window is touched.
        var created = PickupWindow.Create(command.StartsAt, command.EndsAt, command.Capacity);
        if (created.IsFailure)
            return Result<SetPickupWindowCapacityResponse>.Failure(created.Error);

        var existing = await repository.GetByStartAsync(command.StartsAt, cancellationToken);
        if (existing is null)
        {
            var added = await repository.AddAsync(created.Value, cancellationToken);
            if (added.IsFailure)
                return Result<SetPickupWindowCapacityResponse>.Failure(added.Error);

            return Result<SetPickupWindowCapacityResponse>.Success(ToResponse(created.Value));
        }

        var changed = existing.ChangeCapacity(command.Capacity);
        if (changed.IsFailure)
            return Result<SetPickupWindowCapacityResponse>.Failure(changed.Error);

        var updated = await repository.UpdateAsync(existing, cancellationToken);
        if (updated.IsFailure)
            return Result<SetPickupWindowCapacityResponse>.Failure(updated.Error);

        return Result<SetPickupWindowCapacityResponse>.Success(ToResponse(existing));
    }

    private static SetPickupWindowCapacityResponse ToResponse(PickupWindow window) =>
        new(window.Id, window.StartsAt, window.EndsAt, window.Capacity, window.BookedCount, window.AvailableSeats);
}
