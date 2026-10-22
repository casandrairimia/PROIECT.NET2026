using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Tests.Fakes;

namespace CampusCanteen.Api.Tests.Domain;

public class OrderTests
{
    private static readonly TimeZoneInfo CampusZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Bucharest");
    private static readonly DateOnly MenuDate = new(2026, 10, 21);

    [Fact]
    public void Constructor_CreatesPlacedOrderAndSnapshotsLines()
    {
        var lines = new List<OrderLine> { CreateLine(2, 12.5m, 10), CreateLine(1, 8m, 12) };
        var order = CreateOrder(lines: lines);
        lines.Clear();

        Assert.Equal(OrderStatus.Placed, order.Status);
        Assert.Equal(0, order.Version);
        Assert.Equal(MenuDate, order.MenuDate);
        Assert.Equal(33m, order.TotalPrice);
        Assert.Equal(2, order.Lines.Count);
        Assert.Throws<NotSupportedException>(() => ((IList<OrderLine>)order.Lines).Clear());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void Constructor_WithEmptyIdentity_RejectsOrder(int emptyIdIndex)
    {
        var ids = new[] { Id(1), Id(2), Id(3) };
        ids[emptyIdIndex] = Guid.Empty;

        Assert.Throws<ArgumentException>(() => new Order(ids[0], ids[1], ids[2], MenuDate,
            CreateWindow(), [CreateLine()], CreateClock(), CampusZone));
    }

    [Fact]
    public void Constructor_WithNoLines_RejectsOrder()
    {
        Assert.Throws<ArgumentException>(() => CreateOrder(lines: []));
    }

    [Fact]
    public void Constructor_WithNullLine_RejectsOrder()
    {
        Assert.Throws<ArgumentException>(() => CreateOrder(lines: [null!]));
    }

    [Fact]
    public void Constructor_WithNullCollection_RejectsOrder()
    {
        Assert.Throws<ArgumentNullException>(() => new Order(Id(1), Id(2),
            Id(3), MenuDate, CreateWindow(), null!, CreateClock(), CampusZone));
    }

    [Fact]
    public void Constructor_WithDuplicateMenuEntries_RejectsOrder()
    {
        var entryId = Id(4);
        var lines = new[]
        {
            new OrderLine(Id(5), entryId, 1, 10m),
            new OrderLine(Id(6), entryId, 2, 10m)
        };

        Assert.Throws<ArgumentException>(() => CreateOrder(lines: lines));
    }

    [Fact]
    public void Constructor_WithDuplicateLineIds_RejectsOrder()
    {
        var lineId = Id(5);
        Assert.Throws<ArgumentException>(() => CreateOrder(lines:
        [
            new OrderLine(lineId, Id(6), 1, 10m),
            new OrderLine(lineId, Id(7), 1, 10m)
        ]));
    }

    [Theory]
    [InlineData(10, 0)]
    [InlineData(10, 1)]
    public void Constructor_AtOrAfterCutoff_RejectsOrder(int hour, int minute)
    {
        Assert.Throws<InvalidOperationException>(() => CreateOrder(clock: CreateClock(hour, minute)));
    }

    [Fact]
    public void Constructor_OnDifferentDate_RejectsOrder()
    {
        var clock = new ManualTimeProvider(DateTimeOffset.Parse("2026-10-20T09:00:00+03:00"));
        Assert.Throws<InvalidOperationException>(() => CreateOrder(clock));
    }

    [Fact]
    public void Constructor_WithPickupOnAnotherDay_RejectsOrder()
    {
        var start = DateTimeOffset.Parse("2026-10-22T12:00:00+03:00");
        Assert.Throws<ArgumentException>(() => CreateOrder(window: new PickupWindow(start, start.AddMinutes(15))));
    }

    [Fact]
    public void Constructor_WithPastPickup_RejectsOrder()
    {
        var start = DateTimeOffset.Parse("2026-10-21T08:30:00+03:00");
        Assert.Throws<ArgumentException>(() => CreateOrder(window: new PickupWindow(start, start.AddMinutes(15))));
    }

    [Fact]
    public void Constructor_WithOverflowingTotal_RejectsOrder()
    {
        Assert.Throws<ArgumentException>(() => CreateOrder(lines:
            [CreateLine(1, decimal.MaxValue, 10), CreateLine(1, decimal.MaxValue, 12)]));
    }

    [Fact]
    public void Cancel_BeforeCutoff_ChangesStatusOnce()
    {
        var clock = CreateClock();
        var order = CreateOrder(clock);
        clock.SetUtcNow(DateTimeOffset.Parse("2026-10-21T09:59:59+03:00"));

        order.Cancel(clock);

        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Equal(1, order.Version);
        Assert.Throws<InvalidOperationException>(() => order.Cancel(clock));
        Assert.Equal(1, order.Version);
    }

    [Theory]
    [InlineData("2026-10-21T10:00:00+03:00")]
    [InlineData("2026-10-21T10:01:00+03:00")]
    [InlineData("2026-10-22T09:00:00+03:00")]
    public void Cancel_AtOrAfterAbsoluteDeadline_LeavesOrderUnchanged(string now)
    {
        var clock = CreateClock();
        var order = CreateOrder(clock);
        clock.SetUtcNow(DateTimeOffset.Parse(now));

        Assert.Throws<InvalidOperationException>(() => order.Cancel(clock));
        Assert.Equal(OrderStatus.Placed, order.Status);
        Assert.Equal(0, order.Version);
    }

    [Theory]
    [InlineData(21, 7)]
    [InlineData(26, 8)]
    public void CancellationDeadline_UsesCampusTimezoneIncludingDaylightSaving(int day, int utcCutoffHour)
    {
        var date = new DateOnly(2026, 10, day);
        var now = TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(new TimeOnly(9, 0)), CampusZone);
        var pickupStart = TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(new TimeOnly(12, 0)), CampusZone);
        var order = new Order(Id(1), Id(2), Id(3), date,
            new PickupWindow(pickupStart, pickupStart.AddMinutes(15)), [CreateLine()],
            new ManualTimeProvider(now), CampusZone);

        Assert.Equal(new DateTimeOffset(2026, 10, day, utcCutoffHour, 0, 0, TimeSpan.Zero),
            order.CancellationDeadline);
    }

    [Fact]
    public void MarkPickedUp_FromPlaced_ChangesStatus()
    {
        var order = CreateOrder();
        order.MarkPickedUp();

        Assert.Equal(OrderStatus.PickedUp, order.Status);
        Assert.Equal(1, order.Version);
    }

    [Fact]
    public void MarkNoShow_BeforePickupEnds_LeavesOrderUnchanged()
    {
        var clock = CreateClock();
        var order = CreateOrder(clock);
        clock.SetUtcNow(order.PickupWindow.EndsAt.AddSeconds(-1));

        Assert.Throws<InvalidOperationException>(() => order.MarkNoShow(clock));
        Assert.Equal(OrderStatus.Placed, order.Status);
        Assert.Equal(0, order.Version);
    }

    [Fact]
    public void MarkNoShow_WhenPickupEnds_ChangesStatus()
    {
        var clock = CreateClock();
        var order = CreateOrder(clock);
        clock.SetUtcNow(order.PickupWindow.EndsAt);
        order.MarkNoShow(clock);

        Assert.Equal(OrderStatus.NoShow, order.Status);
        Assert.Equal(1, order.Version);
    }

    [Theory]
    [InlineData(OrderStatus.Cancelled)]
    [InlineData(OrderStatus.PickedUp)]
    [InlineData(OrderStatus.NoShow)]
    public void TerminalStatus_RejectsEveryFurtherTransition(OrderStatus terminalStatus)
    {
        var clock = CreateClock();
        var order = CreateOrder(clock);
        switch (terminalStatus)
        {
            case OrderStatus.Cancelled: order.Cancel(clock); break;
            case OrderStatus.PickedUp: order.MarkPickedUp(); break;
            case OrderStatus.NoShow:
                clock.SetUtcNow(order.PickupWindow.EndsAt);
                order.MarkNoShow(clock);
                break;
        }

        Assert.Throws<InvalidOperationException>(() => order.Cancel(clock));
        Assert.Throws<InvalidOperationException>(() => order.MarkPickedUp());
        Assert.Throws<InvalidOperationException>(() => order.MarkNoShow(clock));
        Assert.Equal(terminalStatus, order.Status);
        Assert.Equal(1, order.Version);
    }

    private static Order CreateOrder(ManualTimeProvider? clock = null,
        IEnumerable<OrderLine>? lines = null, PickupWindow? window = null) =>
        new(Id(1), Id(2), Id(3), MenuDate,
            window ?? CreateWindow(), lines ?? [CreateLine()], clock ?? CreateClock(), CampusZone);

    private static OrderLine CreateLine(int quantity = 1, decimal price = 10m, int id = 10) =>
        new(Id(id), Id(id + 1), quantity, price);

    private static Guid Id(int value) => Guid.Parse($"a17c4e92-6b35-4d81-9f20-7a3c5e8b{value:x4}");

    private static ManualTimeProvider CreateClock(int hour = 9, int minute = 0) =>
        new(new DateTimeOffset(2026, 10, 21, hour, minute, 0, TimeSpan.FromHours(3)));

    private static PickupWindow CreateWindow()
    {
        var start = new DateTimeOffset(2026, 10, 21, 12, 0, 0, TimeSpan.FromHours(3));
        return new PickupWindow(start, start.AddMinutes(15));
    }
}
