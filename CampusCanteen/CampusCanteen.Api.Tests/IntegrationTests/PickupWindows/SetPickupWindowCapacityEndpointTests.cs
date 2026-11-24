using CampusCanteen.Api.Domain.Auth;
using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Features.PickupWindows.SetPickupWindowCapacity;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.IntegrationTests.PickupWindows;

public class SetPickupWindowCapacityEndpointTests
{
    private const string Route = "/api/pickup-windows/capacity";
    private static readonly DateTimeOffset Start = new(2026, 11, 2, 12, 0, 0, TimeSpan.FromHours(2));

    [Fact]
    public async Task Given_UnconfiguredWindow_When_SettingCapacity_Then_ReturnsOkAndPersistsWindow()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
        var request = new SetPickupWindowCapacityRequest(Start, Start.AddMinutes(15), 10);

        using var response = await client.PutAsJsonAsync(Route, request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<SetPickupWindowCapacityResponse>();
        body.Should().NotBeNull();
        body!.StartsAt.Should().Be(Start);
        body.EndsAt.Should().Be(Start.AddMinutes(15));
        body.Capacity.Should().Be(10);
        body.BookedCount.Should().Be(0);
        body.AvailableSeats.Should().Be(10);
        var stored = (await IntegrationTestData.ReadPickupWindowsAsync(factory)).Should().ContainSingle().Subject;
        stored.Id.Should().Be(body.Id);
        stored.StartsAt.Should().Be(Start);
        stored.Capacity.Should().Be(10);
        stored.BookedCount.Should().Be(0);
        stored.Version.Should().Be(0);
    }

    [Fact]
    public async Task Given_ConfiguredWindowWithBookings_When_SettingCapacity_Then_ReturnsOkAndPersistsNewCapacity()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
        var window = await IntegrationTestData.SeedPickupWindowAsync(factory, Start, capacity: 10, bookings: 2);
        var request = new SetPickupWindowCapacityRequest(Start, Start.AddMinutes(15), 5);

        using var response = await client.PutAsJsonAsync(Route, request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<SetPickupWindowCapacityResponse>();
        body.Should().Be(new SetPickupWindowCapacityResponse(window.Id, Start, Start.AddMinutes(15), 5, 2, 3));
        var stored = (await IntegrationTestData.ReadPickupWindowsAsync(factory)).Should().ContainSingle().Subject;
        stored.Id.Should().Be(window.Id);
        stored.Capacity.Should().Be(5);
        stored.BookedCount.Should().Be(2);
        stored.Version.Should().Be(window.Version + 1);
    }

    [Fact]
    public async Task Given_ConfiguredWindowAndSameInstantInUtc_When_SettingCapacity_Then_UpdatesSameWindow()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
        var window = await IntegrationTestData.SeedPickupWindowAsync(factory, Start, capacity: 10);
        var utcStart = Start.ToUniversalTime();
        var request = new SetPickupWindowCapacityRequest(utcStart, utcStart.AddMinutes(15), 4);

        using var response = await client.PutAsJsonAsync(Route, request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<SetPickupWindowCapacityResponse>();
        body!.Id.Should().Be(window.Id);
        body.Capacity.Should().Be(4);
        var stored = (await IntegrationTestData.ReadPickupWindowsAsync(factory)).Should().ContainSingle().Subject;
        stored.Id.Should().Be(window.Id);
        stored.Capacity.Should().Be(4);
    }

    [Theory]
    [InlineData(0, 20, 10, "A pickup window must last exactly 15 minutes.")]
    [InlineData(7, 15, 10, "A pickup window must start at :00, :15, :30 or :45.")]
    [InlineData(0, 15, 0, "Capacity must be positive.")]
    public async Task Given_InvalidRequest_When_SettingCapacity_Then_ReturnsBadRequestAndStoresNothing(
        int startMinute, int durationMinutes, int capacity, string expectedMessage)
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
        var start = Start.AddMinutes(startMinute);
        var request = new SetPickupWindowCapacityRequest(start, start.AddMinutes(durationMinutes), capacity);

        using var response = await client.PutAsJsonAsync(Route, request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be(expectedMessage);
        (await IntegrationTestData.ReadPickupWindowsAsync(factory)).Should().BeEmpty();
    }

    [Fact]
    public async Task Given_ConfiguredWindowAndInvalidCapacity_When_SettingCapacity_Then_ReturnsBadRequestAndKeepsWindow()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
        var window = await IntegrationTestData.SeedPickupWindowAsync(factory, Start, capacity: 10, bookings: 1);
        var request = new SetPickupWindowCapacityRequest(Start, Start.AddMinutes(15), 0);

        using var response = await client.PutAsJsonAsync(Route, request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be("Capacity must be positive.");
        (await IntegrationTestData.ReadPickupWindowsAsync(factory)).Should().ContainSingle()
            .Which.Should().BeEquivalentTo(window);
    }

    [Fact]
    public async Task Given_CapacityBelowBookedCount_When_SettingCapacity_Then_ReturnsConflictAndKeepsWindow()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.CanteenAdmin);
        var window = await IntegrationTestData.SeedPickupWindowAsync(factory, Start, capacity: 10, bookings: 2);
        var request = new SetPickupWindowCapacityRequest(Start, Start.AddMinutes(15), 1);

        using var response = await client.PutAsJsonAsync(Route, request);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.Content.ReadFromJsonAsync<string>())
            .Should().Be("Capacity cannot be lower than the 2 orders already booked.");
        (await IntegrationTestData.ReadPickupWindowsAsync(factory)).Should().ContainSingle()
            .Which.Should().BeEquivalentTo(window);
    }
}
