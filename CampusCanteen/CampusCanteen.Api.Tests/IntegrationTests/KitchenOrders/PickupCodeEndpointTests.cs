using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Features.KitchenOrders.PickupCode;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Tests.Fakes;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Tests.IntegrationTests.KitchenOrders;

public sealed class PickupCodeEndpointTests
{
    [Fact]
    public async Task Given_ActiveCode_When_Verifying_Then_ReturnsOrderSummaryWithoutChangingStatus()
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(IntegrationTestData.OrderNow.AddHours(3)));
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        var order = await IntegrationTestData.SeedOrderAsync(factory, seed);

        using var response = await client.PostAsJsonAsync("/api/v1/kitchen/orders/verify-pickup", new PickupCodeRequest(order.PickupCode!));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var summary = await response.Content.ReadFromJsonAsync<PickupCodeSummary>();
        summary!.Items.Should().ContainSingle().Which.Should().BeEquivalentTo(new { Name = "Soup", Quantity = 2 });
        summary.TotalPrice.Should().Be(25m);
        (await ReadOrderAsync(factory, order.Id)).Status.Should().Be(OrderStatus.Placed);
    }

    [Fact]
    public async Task Given_ValidCode_When_Confirming_Then_MarksOrderPickedUpAndConsumesCode()
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(IntegrationTestData.OrderNow.AddHours(3)));
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        var order = await IntegrationTestData.SeedOrderAsync(factory, seed);

        using var response = await client.PostAsJsonAsync("/api/v1/kitchen/orders/confirm-pickup", new PickupCodeRequest(order.PickupCode!));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var stored = await ReadOrderAsync(factory, order.Id);
        stored.Status.Should().Be(OrderStatus.PickedUp);
        stored.PickupCode.Should().BeNull();
        using var reused = await client.PostAsJsonAsync("/api/v1/kitchen/orders/verify-pickup", new PickupCodeRequest(order.PickupCode!));
        reused.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Given_ExpiredCode_When_Verifying_Then_RejectsIt()
    {
        var clock = new ManualTimeProvider(IntegrationTestData.OrderNow.AddHours(3));
        using var factory = new SqliteWebApplicationFactory(clock);
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        var order = await IntegrationTestData.SeedOrderAsync(factory, seed);
        clock.SetUtcNow(seed.Pickup.AddMinutes(15));

        using var response = await client.PostAsJsonAsync("/api/v1/kitchen/orders/verify-pickup", new PickupCodeRequest(order.PickupCode!));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Given_OldDirectPickupRoute_When_Requested_Then_IsNotAvailable()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);

        using var response = await client.PatchAsync($"/api/v1/kitchen/orders/{Guid.NewGuid()}/picked-up", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private static Task<Order> ReadOrderAsync(SqliteWebApplicationFactory factory, Guid id) =>
        factory.CreateScopedService<CampusCanteenDbContext>().Orders.AsNoTracking()
            .Include(value => value.Lines).Include(value => value.PickupWindow).SingleAsync(value => value.Id == id);
}
