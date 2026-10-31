using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Orders;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Domain.Orders;

public class PickupWindowTests
{
    private static readonly DateTimeOffset Start = new(2026, 10, 21, 12, 0, 0, TimeSpan.FromHours(3));

    [Fact]
    public void Given_AlignedFifteenMinuteWindow_When_CreatingPickupWindow_Then_StoresBoundsAndFreeCapacity()
    {
        var result = PickupWindow.Create(Start, Start.AddMinutes(15), 10);

        result.IsSuccess.Should().BeTrue();
        result.Value.Id.Should().NotBe(Guid.Empty);
        result.Value.StartsAt.Should().Be(Start);
        result.Value.EndsAt.Should().Be(Start.AddMinutes(15));
        result.Value.Capacity.Should().Be(10);
        result.Value.BookedCount.Should().Be(0);
        result.Value.AvailableSeats.Should().Be(10);
        result.Value.Version.Should().Be(0);
    }

    [Fact]
    public void Given_SameBounds_When_CreatingTwoPickupWindows_Then_WindowsHaveDifferentIds()
    {
        var first = PickupWindow.Create(Start, Start.AddMinutes(15), 10).Value;

        var second = PickupWindow.Create(Start, Start.AddMinutes(15), 10).Value;

        second.Id.Should().NotBe(first.Id);
    }

    [Theory]
    [InlineData(-15)]
    [InlineData(0)]
    [InlineData(14)]
    [InlineData(16)]
    public void Given_DurationOtherThanFifteenMinutes_When_CreatingPickupWindow_Then_ReturnsValidationError(int minutes)
    {
        var result = PickupWindow.Create(Start, Start.AddMinutes(minutes), 10);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("PickupWindow.InvalidDuration");
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public void Given_BoundsWithDifferentOffsets_When_CreatingPickupWindow_Then_ComparesInstants()
    {
        var end = new DateTimeOffset(2026, 10, 21, 9, 15, 0, TimeSpan.Zero);

        var result = PickupWindow.Create(Start, end, 10);

        result.IsSuccess.Should().BeTrue();
        result.Value.EndsAt.Should().Be(end);
    }

    [Theory]
    [InlineData(7, 0)]
    [InlineData(14, 0)]
    [InlineData(0, 30)]
    public void Given_StartNotOnQuarterHour_When_CreatingPickupWindow_Then_ReturnsValidationError(int minute, int second)
    {
        var start = new DateTimeOffset(2026, 10, 21, 12, minute, second, TimeSpan.FromHours(3));

        var result = PickupWindow.Create(start, start.AddMinutes(15), 10);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("PickupWindow.InvalidStart");
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(15)]
    [InlineData(30)]
    [InlineData(45)]
    public void Given_StartOnQuarterHour_When_CreatingPickupWindow_Then_Succeeds(int minute)
    {
        var start = new DateTimeOffset(2026, 10, 21, 12, minute, 0, TimeSpan.FromHours(3));

        var result = PickupWindow.Create(start, start.AddMinutes(15), 10);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Given_QuarterHourInHalfHourOffset_When_CreatingPickupWindow_Then_Succeeds()
    {
        var start = new DateTimeOffset(2026, 10, 21, 12, 0, 0, new TimeSpan(5, 30, 0));

        var result = PickupWindow.Create(start, start.AddMinutes(15), 10);

        result.IsSuccess.Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Given_NonPositiveCapacity_When_CreatingPickupWindow_Then_ReturnsValidationError(int capacity)
    {
        var result = PickupWindow.Create(Start, Start.AddMinutes(15), capacity);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("PickupWindow.InvalidCapacity");
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public void Given_FreeWindow_When_Reserving_Then_BooksOneSeatAndIncrementsVersion()
    {
        var window = CreateWindow(capacity: 3);

        var result = window.Reserve();

        result.IsSuccess.Should().BeTrue();
        window.BookedCount.Should().Be(1);
        window.AvailableSeats.Should().Be(2);
        window.Version.Should().Be(1);
    }

    [Fact]
    public void Given_WindowWithOneFreeSeat_When_Reserving_Then_WindowBecomesFull()
    {
        var window = CreateWindow(capacity: 2);
        window.Reserve();

        var result = window.Reserve();

        result.IsSuccess.Should().BeTrue();
        window.BookedCount.Should().Be(2);
        window.AvailableSeats.Should().Be(0);
    }

    [Fact]
    public void Given_FullWindow_When_Reserving_Then_ReturnsFullConflictAndKeepsState()
    {
        var window = CreateWindow(capacity: 1);
        window.Reserve();

        var result = window.Reserve();

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("PickupWindow.Full");
        result.Error.Type.Should().Be(ErrorType.Conflict);
        window.BookedCount.Should().Be(1);
        window.AvailableSeats.Should().Be(0);
        window.Version.Should().Be(1);
    }

    [Fact]
    public void Given_BookedWindow_When_Releasing_Then_FreesOneSeatAndIncrementsVersion()
    {
        var window = CreateWindow(capacity: 1);
        window.Reserve();

        var result = window.Release();

        result.IsSuccess.Should().BeTrue();
        window.BookedCount.Should().Be(0);
        window.AvailableSeats.Should().Be(1);
        window.Version.Should().Be(2);
    }

    [Fact]
    public void Given_WindowFreedByRelease_When_Reserving_Then_Succeeds()
    {
        var window = CreateWindow(capacity: 1);
        window.Reserve();
        window.Release();

        var result = window.Reserve();

        result.IsSuccess.Should().BeTrue();
        window.BookedCount.Should().Be(1);
    }

    [Fact]
    public void Given_WindowWithoutBookings_When_Releasing_Then_ReturnsConflictAndKeepsState()
    {
        var window = CreateWindow(capacity: 3);

        var result = window.Release();

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("PickupWindow.NothingBooked");
        result.Error.Type.Should().Be(ErrorType.Conflict);
        window.BookedCount.Should().Be(0);
        window.Version.Should().Be(0);
    }

    [Fact]
    public void Given_NewCapacity_When_ChangingCapacity_Then_UpdatesCapacityAndIncrementsVersion()
    {
        var window = CreateWindow(capacity: 3);

        var result = window.ChangeCapacity(8);

        result.IsSuccess.Should().BeTrue();
        window.Capacity.Should().Be(8);
        window.AvailableSeats.Should().Be(8);
        window.Version.Should().Be(1);
    }

    [Fact]
    public void Given_SameCapacity_When_ChangingCapacity_Then_SucceedsWithoutNewVersion()
    {
        var window = CreateWindow(capacity: 3);

        var result = window.ChangeCapacity(3);

        result.IsSuccess.Should().BeTrue();
        window.Capacity.Should().Be(3);
        window.Version.Should().Be(0);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Given_NonPositiveCapacity_When_ChangingCapacity_Then_ReturnsValidationErrorAndKeepsCapacity(int capacity)
    {
        var window = CreateWindow(capacity: 3);

        var result = window.ChangeCapacity(capacity);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("PickupWindow.InvalidCapacity");
        result.Error.Type.Should().Be(ErrorType.Validation);
        window.Capacity.Should().Be(3);
        window.Version.Should().Be(0);
    }

    [Fact]
    public void Given_CapacityBelowBookedCount_When_ChangingCapacity_Then_ReturnsConflictAndKeepsCapacity()
    {
        var window = CreateWindow(capacity: 3);
        window.Reserve();
        window.Reserve();

        var result = window.ChangeCapacity(1);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("PickupWindow.CapacityBelowBooked");
        result.Error.Type.Should().Be(ErrorType.Conflict);
        window.Capacity.Should().Be(3);
        window.BookedCount.Should().Be(2);
        window.Version.Should().Be(2);
    }

    [Fact]
    public void Given_CapacityEqualToBookedCount_When_ChangingCapacity_Then_WindowBecomesFull()
    {
        var window = CreateWindow(capacity: 3);
        window.Reserve();
        window.Reserve();

        var result = window.ChangeCapacity(2);

        result.IsSuccess.Should().BeTrue();
        window.Capacity.Should().Be(2);
        window.AvailableSeats.Should().Be(0);
    }

    private static PickupWindow CreateWindow(int capacity) =>
        PickupWindow.Create(Start, Start.AddMinutes(15), capacity).Value;
}
