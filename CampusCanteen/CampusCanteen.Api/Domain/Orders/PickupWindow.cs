namespace CampusCanteen.Api.Domain.Orders;

public sealed record PickupWindow
{
    public DateTimeOffset StartsAt { get; }
    public DateTimeOffset EndsAt { get; }

    public PickupWindow(DateTimeOffset startsAt, DateTimeOffset endsAt)
    {
        if (endsAt - startsAt != TimeSpan.FromMinutes(15))
        {
            throw new ArgumentException("A pickup window must last exactly 15 minutes.", nameof(endsAt));
        }

        StartsAt = startsAt;
        EndsAt = endsAt;
    }
}
