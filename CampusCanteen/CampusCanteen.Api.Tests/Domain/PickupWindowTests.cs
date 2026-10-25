using CampusCanteen.Api.Domain.Orders;

namespace CampusCanteen.Api.Tests.Domain;

public class PickupWindowTests
{
    [Fact]
    public void GivenFifteenMinuteDuration_WhenCreatingPickupWindow_ThenCreatesValueObject()
    {
        var start = new DateTimeOffset(2026, 10, 21, 12, 0, 0, TimeSpan.FromHours(3));
        var window = PickupWindow.Create(start, start.AddMinutes(15)).Value!;

        Assert.Equal(start, window.StartsAt);
        Assert.Equal(start.AddMinutes(15), window.EndsAt);
        Assert.Equal(window, PickupWindow.Create(start, start.AddMinutes(15)).Value!);
    }

    [Theory]
    [InlineData(-15)]
    [InlineData(0)]
    [InlineData(14)]
    [InlineData(16)]
    public void GivenInvalidDuration_WhenCreatingPickupWindow_ThenRejectsWindow(int minutes)
    {
        var start = DateTimeOffset.Parse("2026-10-21T12:00:00+03:00");
        Assert.True((PickupWindow.Create(start, start.AddMinutes(minutes))).IsFailure);
    }

    [Fact]
    public void GivenDifferentClockOffsets_WhenCreatingPickupWindow_ThenComparesInstants()
    {
        var start = DateTimeOffset.Parse("2026-10-21T12:00:00+03:00");
        var end = DateTimeOffset.Parse("2026-10-21T09:15:00Z");

        Assert.Equal(TimeSpan.FromMinutes(15), PickupWindow.Create(start, end).Value!.EndsAt - start);
    }
}
