using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Domain.Orders;

public sealed record PickupWindow
{
    public DateTimeOffset StartsAt { get; }
    public DateTimeOffset EndsAt { get; }

    public static Result<PickupWindow> Create(DateTimeOffset startsAt, DateTimeOffset endsAt)
    {
        if (endsAt - startsAt != TimeSpan.FromMinutes(15))
        {
            return Result<PickupWindow>.Failure(Error.Validation("PickupWindow.InvalidDuration", "A pickup window must last exactly 15 minutes."));
        }

        return Result<PickupWindow>.Success(new PickupWindow(startsAt, endsAt));
    }

    private PickupWindow(DateTimeOffset startsAt, DateTimeOffset endsAt)
    {
        StartsAt = startsAt;
        EndsAt = endsAt;
    }
}
