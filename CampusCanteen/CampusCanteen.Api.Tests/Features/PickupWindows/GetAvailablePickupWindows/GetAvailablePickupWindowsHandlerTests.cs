using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Features.PickupWindows.GetAvailablePickupWindows;
using CampusCanteen.Api.Tests.Fakes;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Features.PickupWindows.GetAvailablePickupWindows;

public class GetAvailablePickupWindowsHandlerTests
{
    private static readonly DateOnly Date = new(2026, 11, 2);
    private static readonly TimeSpan Offset = TimeSpan.FromHours(2);

    [Fact]
    public async Task Given_NoWindowsOnDate_When_Handling_Then_ReturnsEmptyList()
    {
        var handler = new GetAvailablePickupWindowsHandler(new FakePickupWindowRepository());

        var result = await handler.HandleAsync(new GetAvailablePickupWindowsQuery(Date));

        result.IsSuccess.Should().BeTrue();
        result.Value.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_WindowsOnSeveralDates_When_Handling_Then_ReturnsOnlyRequestedDateOrderedByStart()
    {
        var later = CreateWindow(Date, 12, 30, capacity: 5);
        var earlier = CreateWindow(Date, 12, 0, capacity: 5);
        var otherDay = CreateWindow(Date.AddDays(1), 12, 0, capacity: 5);
        var handler = new GetAvailablePickupWindowsHandler(new FakePickupWindowRepository(later, otherDay, earlier));

        var result = await handler.HandleAsync(new GetAvailablePickupWindowsQuery(Date));

        result.IsSuccess.Should().BeTrue();
        result.Value.Items.Select(item => item.Id).Should().Equal(earlier.Id, later.Id);
    }

    [Fact]
    public async Task Given_FreeAndFullWindows_When_Handling_Then_ReturnsRemainingSeatsAndAvailability()
    {
        var free = CreateWindow(Date, 12, 0, capacity: 3);
        free.Reserve();
        var full = CreateWindow(Date, 12, 15, capacity: 1);
        full.Reserve();
        var handler = new GetAvailablePickupWindowsHandler(new FakePickupWindowRepository(free, full));

        var result = await handler.HandleAsync(new GetAvailablePickupWindowsQuery(Date));

        result.IsSuccess.Should().BeTrue();
        result.Value.Items.Should().Equal(
            new GetAvailablePickupWindowsResponse(free.Id, free.StartsAt, free.EndsAt, 3, 2, true),
            new GetAvailablePickupWindowsResponse(full.Id, full.StartsAt, full.EndsAt, 1, 0, false));
    }

    [Fact]
    public async Task Given_WindowWithFreeSeats_When_Handling_Then_DoesNotBookASeat()
    {
        var window = CreateWindow(Date, 12, 0, capacity: 3);
        var repository = new FakePickupWindowRepository(window);
        var handler = new GetAvailablePickupWindowsHandler(repository);

        await handler.HandleAsync(new GetAvailablePickupWindowsQuery(Date));

        window.BookedCount.Should().Be(0);
        window.Version.Should().Be(0);
        repository.Windows.Should().ContainSingle();
    }

    private static PickupWindow CreateWindow(DateOnly date, int hour, int minute, int capacity)
    {
        var start = new DateTimeOffset(date.ToDateTime(new TimeOnly(hour, minute)), Offset);
        return PickupWindow.Create(start, start.AddMinutes(15), capacity).Value;
    }
}
