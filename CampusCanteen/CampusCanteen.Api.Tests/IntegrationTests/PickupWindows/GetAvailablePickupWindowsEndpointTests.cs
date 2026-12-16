using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Features.PickupWindows.GetAvailablePickupWindows;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.IntegrationTests.PickupWindows;

public class GetAvailablePickupWindowsEndpointTests
{
    private const string Route = "/api/pickup-windows";
    private static readonly TimeSpan Offset = TimeSpan.FromHours(2);

    [Fact]
    public async Task Given_NoWindowsOnDate_When_GettingAvailableWindows_Then_ReturnsOkWithEmptyList()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var otherDay = await IntegrationTestData.SeedPickupWindowAsync(factory, At(3, 12, 0), capacity: 5);

        using var response = await client.GetAsync($"{Route}?date=2026-11-02");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<List<GetAvailablePickupWindowsResponse>>()).Should().BeEmpty();
        (await IntegrationTestData.ReadPickupWindowsAsync(factory)).Should().ContainSingle()
            .Which.Should().BeEquivalentTo(otherDay);
    }

    [Fact]
    public async Task Given_FreeAndFullWindows_When_GettingAvailableWindows_Then_ReturnsDateWindowsOrderedWithSeats()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var full = await IntegrationTestData.SeedPickupWindowAsync(factory, At(2, 12, 15), capacity: 2, bookings: 2);
        var free = await IntegrationTestData.SeedPickupWindowAsync(factory, At(2, 12, 0), capacity: 5, bookings: 1);
        var otherDay = await IntegrationTestData.SeedPickupWindowAsync(factory, At(3, 12, 0), capacity: 5);

        using var response = await client.GetAsync($"{Route}?date=2026-11-02");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<List<GetAvailablePickupWindowsResponse>>();
        body.Should().Equal(
            new GetAvailablePickupWindowsResponse(free.Id, free.StartsAt, free.EndsAt, 5, 4, true),
            new GetAvailablePickupWindowsResponse(full.Id, full.StartsAt, full.EndsAt, 2, 0, false));
        (await IntegrationTestData.ReadPickupWindowsAsync(factory)).Should().BeEquivalentTo([full, free, otherDay]);
    }

    [Fact]
    public async Task Given_MissingDate_When_GettingAvailableWindows_Then_ReturnsBadRequestAndKeepsWindows()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var window = await IntegrationTestData.SeedPickupWindowAsync(factory, At(2, 12, 0), capacity: 5);

        using var response = await client.GetAsync(Route);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
        (await response.Content.ReadAsStringAsync()).Should().Contain("\"status\":400");
        (await IntegrationTestData.ReadPickupWindowsAsync(factory)).Should().ContainSingle()
            .Which.Should().BeEquivalentTo(window);
    }

    private static DateTimeOffset At(int day, int hour, int minute) =>
        new(2026, 11, day, hour, minute, 0, Offset);
}
