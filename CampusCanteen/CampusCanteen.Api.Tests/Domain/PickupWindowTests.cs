using CampusCanteen.Api.Domain.Orders;

namespace CampusCanteen.Api.Tests.Domain;

public class PickupWindowTests
{
    [Fact]
    public void GivenFifteenMinuteDuration_WhenCreatingPickupWindow_ThenCreatesValueObject()
    {
        var start = new DateTimeOffset(2026, 10, 21, 12, 0, 0, TimeSpan.FromHours(3));
        var window = new PickupWindow(start, start.AddMinutes(15));

        Assert.Equal(start, window.StartsAt);
        Assert.Equal(start.AddMinutes(15), window.EndsAt);
        Assert.Equal(window, new PickupWindow(start, start.AddMinutes(15)));
    }

    [Theory]
    [InlineData(-15)]
    [InlineData(0)]
    [InlineData(14)]
    [InlineData(16)]
    public void GivenInvalidDuration_WhenCreatingPickupWindow_ThenRejectsWindow(int minutes)
    {
        var start = DateTimeOffset.Parse("2026-10-21T12:00:00+03:00");
        Assert.Throws<ArgumentException>(() => new PickupWindow(start, start.AddMinutes(minutes)));
    }

    [Fact]
    public void GivenDifferentClockOffsets_WhenCreatingPickupWindow_ThenComparesInstants()
    {
        var start = DateTimeOffset.Parse("2026-10-21T12:00:00+03:00");
        var end = DateTimeOffset.Parse("2026-10-21T09:15:00Z");

        Assert.Equal(TimeSpan.FromMinutes(15), new PickupWindow(start, end).EndsAt - start);
    }
}
