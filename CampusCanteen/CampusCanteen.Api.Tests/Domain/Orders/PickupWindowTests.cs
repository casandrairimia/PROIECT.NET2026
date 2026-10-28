using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Orders;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Domain.Orders;

public class PickupWindowTests
{
    private static readonly DateTimeOffset Start = new(2026, 10, 21, 12, 0, 0, TimeSpan.FromHours(3));

    [Fact]
    public void Given_FifteenMinuteDuration_When_CreatingPickupWindow_Then_StoresBounds()
    {
        var result = PickupWindow.Create(Start, Start.AddMinutes(15));

        result.IsSuccess.Should().BeTrue();
        result.Value.StartsAt.Should().Be(Start);
        result.Value.EndsAt.Should().Be(Start.AddMinutes(15));
    }

    [Fact]
    public void Given_SameBounds_When_CreatingTwoPickupWindows_Then_WindowsAreEqual()
    {
        var first = PickupWindow.Create(Start, Start.AddMinutes(15)).Value;

        var second = PickupWindow.Create(Start, Start.AddMinutes(15)).Value;

        second.Should().Be(first);
    }

    [Theory]
    [InlineData(-15)]
    [InlineData(0)]
    [InlineData(14)]
    [InlineData(16)]
    public void Given_DurationOtherThanFifteenMinutes_When_CreatingPickupWindow_Then_ReturnsValidationError(int minutes)
    {
        var result = PickupWindow.Create(Start, Start.AddMinutes(minutes));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("PickupWindow.InvalidDuration");
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public void Given_BoundsWithDifferentOffsets_When_CreatingPickupWindow_Then_ComparesInstants()
    {
        var end = new DateTimeOffset(2026, 10, 21, 9, 15, 0, TimeSpan.Zero);

        var result = PickupWindow.Create(Start, end);

        result.IsSuccess.Should().BeTrue();
        result.Value.EndsAt.Should().Be(end);
    }
}
