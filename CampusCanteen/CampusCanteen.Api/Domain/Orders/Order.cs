namespace CampusCanteen.Api.Domain.Orders;

public sealed class Order
{
    private readonly IReadOnlyList<OrderLine> _lines;

    public Guid Id { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid DailyMenuId { get; private set; }
    public DateOnly MenuDate { get; private set; }
    public DateTimeOffset PlacedAt { get; private set; }
    public DateTimeOffset CancellationDeadline { get; private set; }
    public PickupWindow PickupWindow { get; private set; }
    public OrderStatus Status { get; private set; }
    public decimal TotalPrice { get; private set; }
    public long Version { get; private set; }
    public IReadOnlyList<OrderLine> Lines => _lines;

    public Order(
        Guid id,
        Guid studentId,
        Guid dailyMenuId,
        DateOnly menuDate,
        PickupWindow pickupWindow,
        IEnumerable<OrderLine> lines,
        TimeProvider timeProvider,
        TimeZoneInfo campusTimeZone)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Order ID cannot be empty.", nameof(id));
        if (studentId == Guid.Empty)
            throw new ArgumentException("Student ID cannot be empty.", nameof(studentId));
        if (dailyMenuId == Guid.Empty)
            throw new ArgumentException("Daily menu ID cannot be empty.", nameof(dailyMenuId));
        if (menuDate == default)
            throw new ArgumentException("A menu date is required.", nameof(menuDate));

        ArgumentNullException.ThrowIfNull(pickupWindow);
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(campusTimeZone);

        var snapshot = lines.ToList();
        if (snapshot.Count == 0 || snapshot.Any(line => line is null))
            throw new ArgumentException("An order must contain at least one non-null line.", nameof(lines));
        if (snapshot.Select(line => line.Id).Distinct().Count() != snapshot.Count)
            throw new ArgumentException("Order line IDs must be unique within an order.", nameof(lines));
        if (snapshot.Select(line => line.DailyMenuEntryId).Distinct().Count() != snapshot.Count)
            throw new ArgumentException("Use one line per menu entry and increase its quantity instead.", nameof(lines));

        var pickupStart = TimeZoneInfo.ConvertTime(pickupWindow.StartsAt, campusTimeZone);
        var pickupEnd = TimeZoneInfo.ConvertTime(pickupWindow.EndsAt, campusTimeZone);
        if (DateOnly.FromDateTime(pickupStart.DateTime) != menuDate ||
            DateOnly.FromDateTime(pickupEnd.DateTime) != menuDate)
            throw new ArgumentException("The pickup window must fall on the menu date.", nameof(pickupWindow));

        var cutoffLocal = menuDate.ToDateTime(new TimeOnly(10, 0), DateTimeKind.Unspecified);
        var deadline = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(cutoffLocal, campusTimeZone));
        var now = timeProvider.GetUtcNow();
        var campusNow = TimeZoneInfo.ConvertTime(now, campusTimeZone);
        if (DateOnly.FromDateTime(campusNow.DateTime) != menuDate || now >= deadline)
            throw new InvalidOperationException("Orders can be placed only on the menu date before 10:00 campus time.");
        if (pickupWindow.StartsAt < now)
            throw new ArgumentException("The pickup window cannot start in the past.", nameof(pickupWindow));

        decimal total;
        try
        {
            total = snapshot.Sum(line => line.Subtotal);
        }
        catch (OverflowException ex)
        {
            throw new ArgumentException("The order total is too large.", nameof(lines), ex);
        }

        Id = id;
        StudentId = studentId;
        DailyMenuId = dailyMenuId;
        MenuDate = menuDate;
        PickupWindow = pickupWindow;
        _lines = snapshot.AsReadOnly();
        PlacedAt = now;
        CancellationDeadline = deadline;
        TotalPrice = total;
        Status = OrderStatus.Placed;
    }

    public void Cancel(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        EnsurePlaced();
        if (timeProvider.GetUtcNow() >= CancellationDeadline)
            throw new InvalidOperationException("Orders can only be cancelled before 10:00 on the menu date.");

        Status = OrderStatus.Cancelled;
        Version++;
    }

    public void MarkPickedUp()
    {
        EnsurePlaced();
        Status = OrderStatus.PickedUp;
        Version++;
    }

    public void MarkNoShow(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        EnsurePlaced();
        if (timeProvider.GetUtcNow() < PickupWindow.EndsAt)
            throw new InvalidOperationException("An order can be marked as no-show only after its pickup window ends.");

        Status = OrderStatus.NoShow;
        Version++;
    }

    private void EnsurePlaced()
    {
        if (Status != OrderStatus.Placed)
            throw new InvalidOperationException("Only a placed order can change status.");
    }
}
