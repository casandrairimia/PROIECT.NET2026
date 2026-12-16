using CampusCanteen.Api.Domain.Common;
using System.Security.Cryptography;

namespace CampusCanteen.Api.Domain.Orders;

public sealed class Order
{
    private readonly List<OrderLine> _lines = new();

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
    public string? PickupCode { get; private set; }
    public IReadOnlyList<OrderLine> Lines => _lines.AsReadOnly();

    // EF Core materializes the persisted order and its relationships.
    private Order()
    {
        PickupWindow = null!;
    }

    public static Result<Order> Create(
        Guid studentId,
        Guid dailyMenuId,
        DateOnly menuDate,
        PickupWindow pickupWindow,
        IEnumerable<OrderLine> lines,
        TimeProvider timeProvider,
        TimeZoneInfo campusTimeZone)
    {
        if (studentId == Guid.Empty)
            return Result<Order>.Failure(Error.Validation("Order.EmptyStudentId", "Student ID cannot be empty."));
        if (dailyMenuId == Guid.Empty)
            return Result<Order>.Failure(Error.Validation("Order.EmptyDailyMenuId", "Daily menu ID cannot be empty."));
        if (menuDate == default)
            return Result<Order>.Failure(Error.Validation("Order.InvalidDate", "A menu date is required."));

        if (pickupWindow is null)
            return Result<Order>.Failure(Error.Validation("Order.NullPickupWindow", "pickupWindow is required."));
        if (lines is null)
            return Result<Order>.Failure(Error.Validation("Order.NullLines", "lines is required."));
        if (timeProvider is null)
            return Result<Order>.Failure(Error.Validation("Order.NullTimeProvider", "timeProvider is required."));
        if (campusTimeZone is null)
            return Result<Order>.Failure(Error.Validation("Order.NullTimeZone", "campusTimeZone is required."));

        var snapshot = lines.ToList();
        if (snapshot.Count == 0 || snapshot.Any(line => line is null))
            return Result<Order>.Failure(Error.Validation("Order.InvalidLines", "An order must contain at least one non-null line."));
        if (snapshot.Select(line => line.Id).Distinct().Count() != snapshot.Count)
            return Result<Order>.Failure(Error.Validation("Order.DuplicateLineIds", "Order line IDs must be unique within an order."));
        if (snapshot.Select(line => line.DailyMenuEntryId).Distinct().Count() != snapshot.Count)
            return Result<Order>.Failure(Error.Validation("Order.DuplicateEntries", "Use one line per menu entry and increase its quantity instead."));

        var pickupStart = TimeZoneInfo.ConvertTime(pickupWindow.StartsAt, campusTimeZone);
        var pickupEnd = TimeZoneInfo.ConvertTime(pickupWindow.EndsAt, campusTimeZone);
        if (DateOnly.FromDateTime(pickupStart.DateTime) != menuDate ||
            DateOnly.FromDateTime(pickupEnd.DateTime) != menuDate)
            return Result<Order>.Failure(Error.Validation("Order.PickupDateMismatch", "The pickup window must fall on the menu date."));


        var cutoffLocal = menuDate.ToDateTime(new TimeOnly(10, 0), DateTimeKind.Unspecified);
        if (campusTimeZone.IsInvalidTime(cutoffLocal))
            return Result<Order>.Failure(Error.Validation("Order.InvalidCutoff", "The cutoff time does not exist in the campus time zone."));
        var cutoffUtcTicks = cutoffLocal.Ticks - campusTimeZone.GetUtcOffset(cutoffLocal).Ticks;
        if (cutoffUtcTicks < DateTime.MinValue.Ticks || cutoffUtcTicks > DateTime.MaxValue.Ticks)
            return Result<Order>.Failure(Error.Validation("Order.InvalidCutoff", "The cutoff time is outside the supported date range."));
        var deadline = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(cutoffLocal, campusTimeZone));
        var now = timeProvider.GetUtcNow();
        var campusNow = TimeZoneInfo.ConvertTime(now, campusTimeZone);
        if (DateOnly.FromDateTime(campusNow.DateTime) != menuDate || now >= deadline)
            return Result<Order>.Failure(Error.Conflict("Order.OrderingClosed", "Orders can be placed only on the menu date before 10:00 campus time."));
        if (pickupWindow.StartsAt < now)
            return Result<Order>.Failure(Error.Validation("Order.PickupInPast", "The pickup window cannot start in the past."));

        decimal total = 0;
        foreach (var line in snapshot)
        {
            if (line.Subtotal > decimal.MaxValue - total)
                return Result<Order>.Failure(Error.Validation("Order.TotalTooLarge", "The order total is too large."));
            total += line.Subtotal;
        }

        return Result<Order>.Success(new Order(studentId, dailyMenuId, menuDate,
            pickupWindow, snapshot.AsReadOnly(), now, deadline, total));
    }

    private Order(Guid studentId, Guid dailyMenuId, DateOnly menuDate,
        PickupWindow pickupWindow, IReadOnlyList<OrderLine> lines, DateTimeOffset placedAt,
        DateTimeOffset cancellationDeadline, decimal total)
    {
        Id = Guid.NewGuid();
        StudentId = studentId;
        DailyMenuId = dailyMenuId;
        MenuDate = menuDate;
        PickupWindow = pickupWindow;
        _lines.AddRange(lines);
        PlacedAt = placedAt;
        CancellationDeadline = cancellationDeadline;
        TotalPrice = total;
        Status = OrderStatus.Placed;
        PickupCode = RandomNumberGenerator.GetInt32(0, 1_000_000_000).ToString("D9");
    }

    public Result<bool> Cancel(TimeProvider timeProvider)
    {
        if (timeProvider is null)
            return Result<bool>.Failure(Error.Validation("Order.NullTimeProvider", "timeProvider is required."));
        var placed = EnsurePlaced();
        if (placed.IsFailure)
            return placed;
        if (timeProvider.GetUtcNow() >= CancellationDeadline)
            return Result<bool>.Failure(Error.Conflict("Order.CancellationClosed", "Orders can only be cancelled before 10:00 on the menu date."));

        Status = OrderStatus.Cancelled;
        PickupCode = null;
        Version++;
        return Result<bool>.Success(true);
    }

    public Result<bool> MarkReady()
    {
        var placed = EnsurePlaced();
        if (placed.IsFailure)
            return placed;

        Status = OrderStatus.Ready;
        Version++;
        return Result<bool>.Success(true);
    }

    public Result<bool> MarkPickedUp()
    {
        var placed = EnsurePlaced(allowReady: true);
        if (placed.IsFailure)
            return placed;
        Status = OrderStatus.PickedUp;
        PickupCode = null;
        Version++;
        return Result<bool>.Success(true);
    }

    public Result<bool> MarkNoShow(TimeProvider timeProvider)
    {
        if (timeProvider is null)
            return Result<bool>.Failure(Error.Validation("Order.NullTimeProvider", "timeProvider is required."));
        var placed = EnsurePlaced(allowReady: true);
        if (placed.IsFailure)
            return placed;
        if (timeProvider.GetUtcNow() < PickupWindow.EndsAt)
            return Result<bool>.Failure(Error.Conflict("Order.PickupNotEnded", "An order can be marked as no-show only after its pickup window ends."));

        Status = OrderStatus.NoShow;
        PickupCode = null;
        Version++;
        return Result<bool>.Success(true);
    }

    private Result<bool> EnsurePlaced(bool allowReady = false)
    {
        if (Status != OrderStatus.Placed && !(allowReady && Status == OrderStatus.Ready))
            return Result<bool>.Failure(Error.Conflict("Order.InvalidStatus", "Only a placed order can change status."));
        return Result<bool>.Success(true);
    }
}
