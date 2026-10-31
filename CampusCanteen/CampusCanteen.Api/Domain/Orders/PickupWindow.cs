using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Domain.Orders;

public sealed class PickupWindow
{
    private static readonly TimeSpan Duration = TimeSpan.FromMinutes(15);

    public Guid Id { get; private set; }
    public DateTimeOffset StartsAt { get; private set; }
    public DateTimeOffset EndsAt { get; private set; }
    public int Capacity { get; private set; }
    public int BookedCount { get; private set; }
    public long Version { get; private set; }

    public int AvailableSeats => Capacity - BookedCount;

    public static Result<PickupWindow> Create(DateTimeOffset startsAt, DateTimeOffset endsAt, int capacity)
    {
        if (endsAt - startsAt != Duration)
        {
            return Result<PickupWindow>.Failure(Error.Validation("PickupWindow.InvalidDuration", "A pickup window must last exactly 15 minutes."));
        }

        // Checked on the UTC instant, so the result does not depend on the offset the client sent.
        if (startsAt.UtcTicks % Duration.Ticks != 0)
        {
            return Result<PickupWindow>.Failure(Error.Validation("PickupWindow.InvalidStart", "A pickup window must start at :00, :15, :30 or :45."));
        }

        if (capacity <= 0)
        {
            return Result<PickupWindow>.Failure(Error.Validation("PickupWindow.InvalidCapacity", "Capacity must be positive."));
        }

        return Result<PickupWindow>.Success(new PickupWindow(Guid.NewGuid(), startsAt, endsAt, capacity, 0, 0));
    }

    // Single constructor; EF Core also binds it to restore persisted state.
    private PickupWindow(Guid id, DateTimeOffset startsAt, DateTimeOffset endsAt, int capacity, int bookedCount, long version)
    {
        Id = id;
        StartsAt = startsAt;
        EndsAt = endsAt;
        Capacity = capacity;
        BookedCount = bookedCount;
        Version = version;
    }

    // Showing free seats does not hold one; placing an order must call Reserve again.
    public Result<bool> Reserve()
    {
        if (BookedCount >= Capacity)
            return Result<bool>.Failure(Error.Conflict("PickupWindow.Full", "The pickup window is full."));

        BookedCount++;
        Version++;
        return Result<bool>.Success(true);
    }

    public Result<bool> Release()
    {
        if (BookedCount == 0)
            return Result<bool>.Failure(Error.Conflict("PickupWindow.NothingBooked", "The pickup window has no booked orders to release."));

        BookedCount--;
        Version++;
        return Result<bool>.Success(true);
    }

    public Result<bool> ChangeCapacity(int newCapacity)
    {
        if (newCapacity <= 0)
            return Result<bool>.Failure(Error.Validation("PickupWindow.InvalidCapacity", "Capacity must be positive."));

        if (newCapacity < BookedCount)
            return Result<bool>.Failure(Error.Conflict("PickupWindow.CapacityBelowBooked", $"Capacity cannot be lower than the {BookedCount} orders already booked."));

        if (newCapacity == Capacity)
            return Result<bool>.Success(true);

        Capacity = newCapacity;
        Version++;
        return Result<bool>.Success(true);
    }
}
