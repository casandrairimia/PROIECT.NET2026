using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Tests.Fakes;

namespace CampusCanteen.Api.Tests.Domain;

public class OrderTests
{
    private static readonly TimeZoneInfo CampusZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Bucharest");
    private static readonly DateOnly MenuDate = new(2026, 10, 21);
    private static readonly Guid StudentId = Guid.Parse("a17c4e92-6b35-4d81-9f20-7a3c5e8b0002");
    private static readonly Guid DailyMenuId = Guid.Parse("a17c4e92-6b35-4d81-9f20-7a3c5e8b0003");
    private static readonly Guid FirstEntryId = Guid.Parse("a17c4e92-6b35-4d81-9f20-7a3c5e8b000b");
    private static readonly Guid SecondEntryId = Guid.Parse("a17c4e92-6b35-4d81-9f20-7a3c5e8b000d");

    [Fact]
    public void GivenValidOrderData_WhenCreatingOrder_ThenPlacesOrderAndSnapshotsLines()
    {
        var lines = new List<OrderLine> { CreateLine(2, 12.5m, FirstEntryId), CreateLine(1, 8m, SecondEntryId) };
        var order = CreateOrder(lines: lines);
        lines.Clear();

        Assert.Equal(OrderStatus.Placed, order.Status);
        Assert.NotEqual(Guid.Empty, order.Id);
        Assert.Equal(0, order.Version);
        Assert.Equal(MenuDate, order.MenuDate);
        Assert.Equal(33m, order.TotalPrice);
        Assert.Equal(2, order.Lines.Count);
        Assert.Throws<NotSupportedException>(() => ((IList<OrderLine>)order.Lines).Clear());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void GivenEmptyIdentity_WhenCreatingOrder_ThenRejectsOrder(int emptyIdIndex)
    {
        var ids = new[] { Guid.Parse("a17c4e92-6b35-4d81-9f20-7a3c5e8b0001"), StudentId, DailyMenuId };
        ids[emptyIdIndex] = Guid.Empty;

        Assert.True((Order.Create(ids[1], ids[2], MenuDate,
            CreateWindow(), [CreateLine()], CreateClock(), CampusZone)).IsFailure);
    }

    [Fact]
    public void GivenNoLines_WhenCreatingOrder_ThenRejectsOrder()
    {
        Assert.True((CreateOrderResult(lines: [])).IsFailure);
    }

    [Fact]
    public void GivenNullLine_WhenCreatingOrder_ThenRejectsOrder()
    {
        Assert.True((CreateOrderResult(lines: [null!])).IsFailure);
    }

    [Fact]
    public void GivenNullLineCollection_WhenCreatingOrder_ThenRejectsOrder()
    {
        Assert.True((Order.Create(StudentId,
            DailyMenuId, MenuDate, CreateWindow(), null!, CreateClock(), CampusZone)).IsFailure);
    }

    [Fact]
    public void GivenDuplicateMenuEntries_WhenCreatingOrder_ThenRejectsOrder()
    {
        var entryId = Guid.Parse("a17c4e92-6b35-4d81-9f20-7a3c5e8b0004");
        var lines = new[]
        {
            OrderLine.Create(entryId, 1, 10m).Value,
            OrderLine.Create(entryId, 2, 10m).Value
        };

        Assert.True((CreateOrderResult(lines: lines)).IsFailure);
    }

    [Fact]
    public void Create_WithSameLineTwice_ReturnsDuplicateLineIdsFailure()
    {
        var line = CreateLine();
        var result = CreateOrderResult(lines: [line, line]);

        Assert.True(result.IsFailure);
        Assert.Equal("Order.DuplicateLineIds", result.Error.Code);
    }

    [Theory]
    [InlineData(10, 0)]
    [InlineData(10, 1)]
    public void GivenTimeAtOrAfterCutoff_WhenCreatingOrder_ThenRejectsOrder(int hour, int minute)
    {
        Assert.True((CreateOrderResult(clock: CreateClock(hour, minute))).IsFailure);
    }

    [Fact]
    public void GivenDifferentDate_WhenCreatingOrder_ThenRejectsOrder()
    {
        var clock = new ManualTimeProvider(DateTimeOffset.Parse("2026-10-20T09:00:00+03:00"));
        Assert.True((CreateOrderResult(clock)).IsFailure);
    }

    [Fact]
    public void GivenPickupOnAnotherDay_WhenCreatingOrder_ThenRejectsOrder()
    {
        var start = DateTimeOffset.Parse("2026-10-22T12:00:00+03:00");
        Assert.True((CreateOrderResult(window: PickupWindow.Create(start, start.AddMinutes(15)).Value)).IsFailure);
    }

    [Fact]
    public void GivenPastPickup_WhenCreatingOrder_ThenRejectsOrder()
    {
        var start = DateTimeOffset.Parse("2026-10-21T08:30:00+03:00");
        Assert.True((CreateOrderResult(window: PickupWindow.Create(start, start.AddMinutes(15)).Value)).IsFailure);
    }

    [Fact]
    public void GivenOverflowingTotal_WhenCreatingOrder_ThenRejectsOrder()
    {
        Assert.True((CreateOrderResult(lines:
            [CreateLine(1, decimal.MaxValue, FirstEntryId), CreateLine(1, decimal.MaxValue, SecondEntryId)])).IsFailure);
    }

    [Fact]
    public void GivenPlacedOrderBeforeCutoff_WhenCancelling_ThenChangesStatusOnce()
    {
        var clock = CreateClock();
        var order = CreateOrder(clock);
        clock.SetUtcNow(DateTimeOffset.Parse("2026-10-21T09:59:59+03:00"));

        order.Cancel(clock);

        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Equal(1, order.Version);
        Assert.True((order.Cancel(clock)).IsFailure);
        Assert.Equal(1, order.Version);
    }

    [Theory]
    [InlineData("2026-10-21T10:00:00+03:00")]
    [InlineData("2026-10-21T10:01:00+03:00")]
    [InlineData("2026-10-22T09:00:00+03:00")]
    public void GivenPlacedOrderAtOrAfterDeadline_WhenCancelling_ThenLeavesOrderUnchanged(string now)
    {
        var clock = CreateClock();
        var order = CreateOrder(clock);
        clock.SetUtcNow(DateTimeOffset.Parse(now));

        Assert.True((order.Cancel(clock)).IsFailure);
        Assert.Equal(OrderStatus.Placed, order.Status);
        Assert.Equal(0, order.Version);
    }

    [Theory]
    [InlineData(21, 7)]
    [InlineData(26, 8)]
    public void GivenOrderDateInCampusTimezone_WhenCalculatingCancellationDeadline_ThenAccountsForDaylightSaving(int day, int utcCutoffHour)
    {
        var date = new DateOnly(2026, 10, day);
        var now = TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(new TimeOnly(9, 0)), CampusZone);
        var pickupStart = TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(new TimeOnly(12, 0)), CampusZone);
        var order = Order.Create(StudentId, DailyMenuId, date,
            PickupWindow.Create(pickupStart, pickupStart.AddMinutes(15)).Value, [CreateLine()],
            new ManualTimeProvider(now), CampusZone).Value;

        Assert.Equal(new DateTimeOffset(2026, 10, day, utcCutoffHour, 0, 0, TimeSpan.Zero),
            order.CancellationDeadline);
    }

    [Fact]
    public void GivenPlacedOrder_WhenMarkingPickedUp_ThenChangesStatus()
    {
        var order = CreateOrder();
        order.MarkPickedUp();

        Assert.Equal(OrderStatus.PickedUp, order.Status);
        Assert.Equal(1, order.Version);
    }

    [Fact]
    public void GivenPickupWindowNotEnded_WhenMarkingNoShow_ThenLeavesOrderUnchanged()
    {
        var clock = CreateClock();
        var order = CreateOrder(clock);
        clock.SetUtcNow(order.PickupWindow.EndsAt.AddSeconds(-1));

        Assert.True((order.MarkNoShow(clock)).IsFailure);
        Assert.Equal(OrderStatus.Placed, order.Status);
        Assert.Equal(0, order.Version);
    }

    [Fact]
    public void GivenPickupWindowEnded_WhenMarkingNoShow_ThenChangesStatus()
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
    public void GivenTerminalOrderStatus_WhenApplyingFurtherTransitions_ThenRejectsEveryTransition(OrderStatus terminalStatus)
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

        Assert.True((order.Cancel(clock)).IsFailure);
        Assert.True((order.MarkPickedUp()).IsFailure);
        Assert.True((order.MarkNoShow(clock)).IsFailure);
        Assert.Equal(terminalStatus, order.Status);
        Assert.Equal(1, order.Version);
    }

    private static Result<Order> CreateOrderResult(ManualTimeProvider? clock = null,
        IEnumerable<OrderLine>? lines = null, PickupWindow? window = null) =>
        Order.Create(StudentId, DailyMenuId, MenuDate,
            window ?? CreateWindow(), lines ?? [CreateLine()], clock ?? CreateClock(), CampusZone);

    private static Order CreateOrder(ManualTimeProvider? clock = null,
        IEnumerable<OrderLine>? lines = null, PickupWindow? window = null) =>
        CreateOrderResult(clock, lines, window).Value;

    private static OrderLine CreateLine(int quantity = 1, decimal price = 10m, Guid? entryId = null) =>
        OrderLine.Create(entryId ?? FirstEntryId, quantity, price).Value;


    private static ManualTimeProvider CreateClock(int hour = 9, int minute = 0) =>
        new(new DateTimeOffset(2026, 10, 21, hour, minute, 0, TimeSpan.FromHours(3)));

    private static PickupWindow CreateWindow()
    {
        var start = new DateTimeOffset(2026, 10, 21, 12, 0, 0, TimeSpan.FromHours(3));
        return PickupWindow.Create(start, start.AddMinutes(15)).Value;
    }
}
