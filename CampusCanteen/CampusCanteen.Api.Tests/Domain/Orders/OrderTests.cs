using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Tests.Fakes;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Domain.Orders;

public class OrderTests
{
    private static readonly TimeZoneInfo CampusZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Bucharest");
    private static readonly TimeSpan CampusOffset = TimeSpan.FromHours(3);
    private static readonly DateOnly MenuDate = new(2026, 10, 21);
    private static readonly Guid StudentId = Guid.Parse("a17c4e92-6b35-4d81-9f20-7a3c5e8b0002");
    private static readonly Guid DailyMenuId = Guid.Parse("a17c4e92-6b35-4d81-9f20-7a3c5e8b0003");
    private static readonly Guid FirstEntryId = Guid.Parse("a17c4e92-6b35-4d81-9f20-7a3c5e8b000b");
    private static readonly Guid SecondEntryId = Guid.Parse("a17c4e92-6b35-4d81-9f20-7a3c5e8b000d");

    [Fact]
    public void Given_ValidOrderData_When_CreatingOrder_Then_PlacesOrderWithSnapshotValues()
    {
        var clock = CreateClock();
        var window = CreateWindow();
        var lines = new List<OrderLine> { CreateLine(2, 12.5m, FirstEntryId), CreateLine(1, 8m, SecondEntryId) };

        var result = Order.Create(StudentId, DailyMenuId, MenuDate, window, lines, clock, CampusZone);
        lines.Clear();

        result.IsSuccess.Should().BeTrue();
        result.Value.Id.Should().NotBe(Guid.Empty);
        result.Value.StudentId.Should().Be(StudentId);
        result.Value.DailyMenuId.Should().Be(DailyMenuId);
        result.Value.MenuDate.Should().Be(MenuDate);
        result.Value.PickupWindow.Should().Be(window);
        result.Value.PlacedAt.Should().Be(clock.GetUtcNow());
        result.Value.CancellationDeadline.Should().Be(new DateTimeOffset(2026, 10, 21, 7, 0, 0, TimeSpan.Zero));
        result.Value.Status.Should().Be(OrderStatus.Placed);
        result.Value.TotalPrice.Should().Be(33m);
        result.Value.Version.Should().Be(0);
        result.Value.Lines.Should().HaveCount(2);
    }

    [Fact]
    public void Given_PlacedOrder_When_ModifyingLinesThroughListInterface_Then_ThrowsNotSupportedException()
    {
        var order = CreateOrder();

        var act = () => ((IList<OrderLine>)order.Lines).Clear();

        act.Should().Throw<NotSupportedException>();
    }

    [Fact]
    public void Given_EmptyStudentId_When_CreatingOrder_Then_ReturnsValidationError()
    {
        var result = Order.Create(Guid.Empty, DailyMenuId, MenuDate, CreateWindow(), [CreateLine()], CreateClock(), CampusZone);

        AssertValidationError(result, "Order.EmptyStudentId");
    }

    [Fact]
    public void Given_EmptyDailyMenuId_When_CreatingOrder_Then_ReturnsValidationError()
    {
        var result = Order.Create(StudentId, Guid.Empty, MenuDate, CreateWindow(), [CreateLine()], CreateClock(), CampusZone);

        AssertValidationError(result, "Order.EmptyDailyMenuId");
    }

    [Fact]
    public void Given_DefaultMenuDate_When_CreatingOrder_Then_ReturnsValidationError()
    {
        var result = Order.Create(StudentId, DailyMenuId, default, CreateWindow(), [CreateLine()], CreateClock(), CampusZone);

        AssertValidationError(result, "Order.InvalidDate");
    }

    [Fact]
    public void Given_NullPickupWindow_When_CreatingOrder_Then_ReturnsValidationError()
    {
        var result = Order.Create(StudentId, DailyMenuId, MenuDate, null!, [CreateLine()], CreateClock(), CampusZone);

        AssertValidationError(result, "Order.NullPickupWindow");
    }

    [Fact]
    public void Given_NullLines_When_CreatingOrder_Then_ReturnsValidationError()
    {
        var result = Order.Create(StudentId, DailyMenuId, MenuDate, CreateWindow(), null!, CreateClock(), CampusZone);

        AssertValidationError(result, "Order.NullLines");
    }

    [Fact]
    public void Given_NullTimeProvider_When_CreatingOrder_Then_ReturnsValidationError()
    {
        var result = Order.Create(StudentId, DailyMenuId, MenuDate, CreateWindow(), [CreateLine()], null!, CampusZone);

        AssertValidationError(result, "Order.NullTimeProvider");
    }

    [Fact]
    public void Given_NullTimeZone_When_CreatingOrder_Then_ReturnsValidationError()
    {
        var result = Order.Create(StudentId, DailyMenuId, MenuDate, CreateWindow(), [CreateLine()], CreateClock(), null!);

        AssertValidationError(result, "Order.NullTimeZone");
    }

    [Fact]
    public void Given_NoLines_When_CreatingOrder_Then_ReturnsValidationError()
    {
        var result = CreateOrderResult(lines: []);

        AssertValidationError(result, "Order.InvalidLines");
    }

    [Fact]
    public void Given_NullLine_When_CreatingOrder_Then_ReturnsValidationError()
    {
        var result = CreateOrderResult(lines: [CreateLine(), null!]);

        AssertValidationError(result, "Order.InvalidLines");
    }

    [Fact]
    public void Given_SameLineTwice_When_CreatingOrder_Then_ReturnsValidationError()
    {
        var line = CreateLine();

        var result = CreateOrderResult(lines: [line, line]);

        AssertValidationError(result, "Order.DuplicateLineIds");
    }

    [Fact]
    public void Given_TwoLinesForSameEntry_When_CreatingOrder_Then_ReturnsValidationError()
    {
        var result = CreateOrderResult(lines: [CreateLine(1, 10m, FirstEntryId), CreateLine(2, 10m, FirstEntryId)]);

        AssertValidationError(result, "Order.DuplicateEntries");
    }

    [Fact]
    public void Given_PickupOnAnotherDay_When_CreatingOrder_Then_ReturnsValidationError()
    {
        var result = CreateOrderResult(window: CreateWindow(new DateTimeOffset(2026, 10, 22, 12, 0, 0, CampusOffset)));

        AssertValidationError(result, "Order.PickupDateMismatch");
    }

    [Fact]
    public void Given_PickupEndingAfterMidnight_When_CreatingOrder_Then_ReturnsValidationError()
    {
        var result = CreateOrderResult(window: CreateWindow(new DateTimeOffset(2026, 10, 21, 23, 45, 0, CampusOffset)));

        AssertValidationError(result, "Order.PickupDateMismatch");
    }

    [Fact]
    public void Given_CutoffSkippedByDaylightSavingTransition_When_CreatingOrder_Then_ReturnsValidationError()
    {
        var zone = CreateZoneSkippingTenOClockOnMarch29();
        var menuDate = new DateOnly(2026, 3, 29);
        var window = CreateWindow(new DateTimeOffset(2026, 3, 29, 12, 0, 0, TimeSpan.FromHours(3)));
        var clock = new ManualTimeProvider(new DateTimeOffset(2026, 3, 29, 9, 0, 0, TimeSpan.FromHours(2)));

        var result = Order.Create(StudentId, DailyMenuId, menuDate, window, [CreateLine()], clock, zone);

        AssertValidationError(result, "Order.InvalidCutoff");
        result.Error.Message.Should().Be("The cutoff time does not exist in the campus time zone.");
    }

    [Fact]
    public void Given_CutoffBeyondMaximumUtcDate_When_CreatingOrder_Then_ReturnsValidationError()
    {
        var offset = TimeSpan.FromHours(-14);
        var zone = TimeZoneInfo.CreateCustomTimeZone("Test-14", offset, "Test-14", "Test-14");
        var menuDate = new DateOnly(9999, 12, 31);
        var window = CreateWindow(new DateTimeOffset(9999, 12, 31, 0, 0, 0, offset));

        var result = Order.Create(StudentId, DailyMenuId, menuDate, window, [CreateLine()], CreateClock(), zone);

        AssertValidationError(result, "Order.InvalidCutoff");
        result.Error.Message.Should().Be("The cutoff time is outside the supported date range.");
    }

    [Theory]
    [InlineData(10, 0)]
    [InlineData(10, 1)]
    public void Given_TimeAtOrAfterCutoff_When_CreatingOrder_Then_ReturnsOrderingClosed(int hour, int minute)
    {
        var result = CreateOrderResult(clock: CreateClock(hour, minute));

        AssertConflict(result, "Order.OrderingClosed");
    }

    [Fact]
    public void Given_CampusDateBeforeMenuDate_When_CreatingOrder_Then_ReturnsOrderingClosed()
    {
        var clock = new ManualTimeProvider(new DateTimeOffset(2026, 10, 20, 9, 0, 0, CampusOffset));

        var result = CreateOrderResult(clock: clock);

        AssertConflict(result, "Order.OrderingClosed");
    }

    [Fact]
    public void Given_UtcDateBeforeMenuDateButCampusDateMatches_When_CreatingOrder_Then_PlacesOrder()
    {
        var clock = new ManualTimeProvider(new DateTimeOffset(2026, 10, 20, 22, 30, 0, TimeSpan.Zero));

        var result = CreateOrderResult(clock: clock);

        result.IsSuccess.Should().BeTrue();
        result.Value.Status.Should().Be(OrderStatus.Placed);
    }

    [Fact]
    public void Given_PickupStartingBeforeNow_When_CreatingOrder_Then_ReturnsValidationError()
    {
        var result = CreateOrderResult(window: CreateWindow(new DateTimeOffset(2026, 10, 21, 8, 30, 0, CampusOffset)));

        AssertValidationError(result, "Order.PickupInPast");
    }

    [Fact]
    public void Given_PickupStartingNow_When_CreatingOrder_Then_PlacesOrder()
    {
        var result = CreateOrderResult(window: CreateWindow(new DateTimeOffset(2026, 10, 21, 9, 0, 0, CampusOffset)));

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Given_LinesWhoseTotalOverflows_When_CreatingOrder_Then_ReturnsValidationError()
    {
        var result = CreateOrderResult(lines:
            [CreateLine(1, decimal.MaxValue, FirstEntryId), CreateLine(1, decimal.MaxValue, SecondEntryId)]);

        AssertValidationError(result, "Order.TotalTooLarge");
    }

    [Theory]
    [InlineData(21, 7)]
    [InlineData(26, 8)]
    public void Given_MenuDateAroundDaylightSavingChange_When_CreatingOrder_Then_DeadlineIsTenOClockCampusTime(
        int day, int utcCutoffHour)
    {
        var date = new DateOnly(2026, 10, day);
        var now = TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(new TimeOnly(9, 0)), CampusZone);
        var pickupStart = TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(new TimeOnly(12, 0)), CampusZone);

        var result = Order.Create(StudentId, DailyMenuId, date, CreateWindow(pickupStart),
            [CreateLine()], new ManualTimeProvider(now), CampusZone);

        result.IsSuccess.Should().BeTrue();
        result.Value.CancellationDeadline.Should().Be(new DateTimeOffset(2026, 10, day, utcCutoffHour, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public void Given_PlacedOrderBeforeDeadline_When_Cancelling_Then_CancelsOrder()
    {
        var clock = CreateClock();
        var order = CreateOrder(clock);
        clock.SetUtcNow(new DateTimeOffset(2026, 10, 21, 9, 59, 59, CampusOffset));

        var result = order.Cancel(clock);

        result.IsSuccess.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.Cancelled);
        order.Version.Should().Be(1);
    }

    [Theory]
    [InlineData("2026-10-21T10:00:00+03:00")]
    [InlineData("2026-10-21T10:01:00+03:00")]
    [InlineData("2026-10-22T09:00:00+03:00")]
    public void Given_PlacedOrderAtOrAfterDeadline_When_Cancelling_Then_ReturnsConflictAndKeepsOrder(string now)
    {
        var clock = CreateClock();
        var order = CreateOrder(clock);
        clock.SetUtcNow(DateTimeOffset.Parse(now));

        var result = order.Cancel(clock);

        AssertConflict(result, "Order.CancellationClosed");
        order.Status.Should().Be(OrderStatus.Placed);
        order.Version.Should().Be(0);
    }

    [Fact]
    public void Given_NullTimeProvider_When_Cancelling_Then_ReturnsValidationErrorAndKeepsOrder()
    {
        var order = CreateOrder();

        var result = order.Cancel(null!);

        AssertValidationError(result, "Order.NullTimeProvider");
        order.Status.Should().Be(OrderStatus.Placed);
    }

    [Fact]
    public void Given_CancelledOrder_When_Cancelling_Then_ReturnsInvalidStatusAndKeepsOrder()
    {
        var clock = CreateClock();
        var order = CreateOrder(clock);
        order.Cancel(clock);

        var result = order.Cancel(clock);

        AssertConflict(result, "Order.InvalidStatus");
        order.Status.Should().Be(OrderStatus.Cancelled);
        order.Version.Should().Be(1);
    }

    [Fact]
    public void Given_NoShowOrder_When_Cancelling_Then_ReturnsInvalidStatusAndKeepsOrder()
    {
        var clock = CreateClock();
        var order = CreateOrder(clock);
        clock.SetUtcNow(order.PickupWindow.EndsAt);
        order.MarkNoShow(clock);

        var result = order.Cancel(clock);

        AssertConflict(result, "Order.InvalidStatus");
        order.Status.Should().Be(OrderStatus.NoShow);
        order.Version.Should().Be(1);
    }

    [Fact]
    public void Given_PlacedOrder_When_MarkingPickedUp_Then_MarksOrderPickedUp()
    {
        var order = CreateOrder();

        var result = order.MarkPickedUp();

        result.IsSuccess.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.PickedUp);
        order.Version.Should().Be(1);
    }

    [Fact]
    public void Given_PickedUpOrder_When_MarkingPickedUp_Then_ReturnsInvalidStatusAndKeepsOrder()
    {
        var order = CreateOrder();
        order.MarkPickedUp();

        var result = order.MarkPickedUp();

        AssertConflict(result, "Order.InvalidStatus");
        order.Status.Should().Be(OrderStatus.PickedUp);
        order.Version.Should().Be(1);
    }

    [Fact]
    public void Given_CancelledOrder_When_MarkingPickedUp_Then_ReturnsInvalidStatusAndKeepsOrder()
    {
        var clock = CreateClock();
        var order = CreateOrder(clock);
        order.Cancel(clock);

        var result = order.MarkPickedUp();

        AssertConflict(result, "Order.InvalidStatus");
        order.Status.Should().Be(OrderStatus.Cancelled);
    }

    [Fact]
    public void Given_PickupWindowEnded_When_MarkingNoShow_Then_MarksOrderNoShow()
    {
        var clock = CreateClock();
        var order = CreateOrder(clock);
        clock.SetUtcNow(order.PickupWindow.EndsAt);

        var result = order.MarkNoShow(clock);

        result.IsSuccess.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.NoShow);
        order.Version.Should().Be(1);
    }

    [Fact]
    public void Given_PickupWindowNotEnded_When_MarkingNoShow_Then_ReturnsConflictAndKeepsOrder()
    {
        var clock = CreateClock();
        var order = CreateOrder(clock);
        clock.SetUtcNow(order.PickupWindow.EndsAt.AddSeconds(-1));

        var result = order.MarkNoShow(clock);

        AssertConflict(result, "Order.PickupNotEnded");
        order.Status.Should().Be(OrderStatus.Placed);
        order.Version.Should().Be(0);
    }

    [Fact]
    public void Given_NullTimeProvider_When_MarkingNoShow_Then_ReturnsValidationErrorAndKeepsOrder()
    {
        var order = CreateOrder();

        var result = order.MarkNoShow(null!);

        AssertValidationError(result, "Order.NullTimeProvider");
        order.Status.Should().Be(OrderStatus.Placed);
    }

    [Fact]
    public void Given_PickedUpOrder_When_MarkingNoShow_Then_ReturnsInvalidStatusAndKeepsOrder()
    {
        var clock = CreateClock();
        var order = CreateOrder(clock);
        order.MarkPickedUp();
        clock.SetUtcNow(order.PickupWindow.EndsAt);

        var result = order.MarkNoShow(clock);

        AssertConflict(result, "Order.InvalidStatus");
        order.Status.Should().Be(OrderStatus.PickedUp);
        order.Version.Should().Be(1);
    }

    private static void AssertValidationError<T>(Result<T> result, string code)
    {
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(code);
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    private static void AssertConflict<T>(Result<T> result, string code)
    {
        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(code);
        result.Error.Type.Should().Be(ErrorType.Conflict);
    }

    private static Result<Order> CreateOrderResult(ManualTimeProvider? clock = null,
        IEnumerable<OrderLine>? lines = null, PickupWindow? window = null) =>
        Order.Create(StudentId, DailyMenuId, MenuDate,
            window ?? CreateWindow(), lines ?? [CreateLine()], clock ?? CreateClock(), CampusZone);

    private static Order CreateOrder(ManualTimeProvider? clock = null) =>
        CreateOrderResult(clock).Value;

    private static OrderLine CreateLine(int quantity = 1, decimal price = 10m, Guid? entryId = null) =>
        OrderLine.Create(entryId ?? FirstEntryId, quantity, price).Value;

    private static ManualTimeProvider CreateClock(int hour = 9, int minute = 0) =>
        new(new DateTimeOffset(2026, 10, 21, hour, minute, 0, CampusOffset));

    private static PickupWindow CreateWindow() =>
        CreateWindow(new DateTimeOffset(2026, 10, 21, 12, 0, 0, CampusOffset));

    private static PickupWindow CreateWindow(DateTimeOffset start) =>
        PickupWindow.Create(start, start.AddMinutes(15), 10).Value;

    // Custom zone whose spring-forward transition skips 10:00-10:59 local time on 29 March.
    private static TimeZoneInfo CreateZoneSkippingTenOClockOnMarch29()
    {
        var start = TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 10, 0, 0), 3, 29);
        var end = TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 4, 0, 0), 10, 25);
        var rule = TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(
            new DateTime(2000, 1, 1), new DateTime(2100, 12, 31), TimeSpan.FromHours(1), start, end);

        return TimeZoneInfo.CreateCustomTimeZone(
            "Test-Cutoff-Gap", TimeSpan.FromHours(2), "Test-Cutoff-Gap", "Test-Cutoff-Gap", "Test-Cutoff-Gap-DST", [rule]);
    }
}
