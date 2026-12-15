using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Features.Orders.CancelOrder;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Tests.Fakes;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Tests.IntegrationTests.Orders;

public sealed class CancelOrderEndpointTests
{
    [Theory]
    [InlineData("/api/orders")]
    [InlineData("/api/v1/orders")]
    public async Task Given_PlacedOrderBeforeDeadline_When_Cancelling_Then_RestoresStockAndReleasesWindow(string route)
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(IntegrationTestData.OrderNow));
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        var order = await IntegrationTestData.SeedOrderAsync(factory, seed);
        IntegrationTestData.AuthenticateAs(factory, client, seed.StudentId);

        using var response = await client.PostAsync($"{route}/{order.Id}/cancel", null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<CancelOrderResponse>()).Should()
            .BeEquivalentTo(new CancelOrderResponse(order.Id, "Cancelled"));
        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        var stored = await db.Orders.AsNoTracking().Include(o => o.Lines).Include(o => o.PickupWindow).SingleAsync();
        stored.Status.Should().Be(OrderStatus.Cancelled);
        stored.TotalPrice.Should().Be(25m);
        stored.Lines.Should().ContainSingle().Which.Quantity.Should().Be(2);
        stored.PickupWindow.BookedCount.Should().Be(0);
        (await db.DailyMenus.AsNoTracking().Include(m => m.Entries).SingleAsync())
            .Entries.Should().ContainSingle().Which.AvailableStock.Should().Be(5);
    }

    [Fact]
    public async Task Given_UnknownOrder_When_Cancelling_Then_ReturnsNotFoundWithoutChanges()
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(IntegrationTestData.OrderNow));
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, Guid.NewGuid());
        var before = await IntegrationTestData.ReadOrderStateAsync(factory);

        using var response = await client.PostAsync($"/api/orders/{Guid.NewGuid()}/cancel", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be("Comanda nu există.");
        (await IntegrationTestData.ReadOrderStateAsync(factory)).Should().BeEquivalentTo(before);
    }

    [Theory]
    [InlineData("/api/orders")]
    [InlineData("/api/v1/orders")]
    public async Task Given_OtherStudentsOrder_When_Cancelling_Then_ReturnsNotFoundAndKeepsOrderStockAndWindow(string route)
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(IntegrationTestData.OrderNow));
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        var order = await IntegrationTestData.SeedOrderAsync(factory, seed);
        IntegrationTestData.AuthenticateAs(factory, client, Guid.NewGuid());
        var before = await IntegrationTestData.ReadOrderStateAsync(factory);

        using var response = await client.PostAsync($"{route}/{order.Id}/cancel", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be("Comanda nu există.");
        (await IntegrationTestData.ReadOrderStateAsync(factory)).Should().BeEquivalentTo(before);
    }

    [Theory]
    [InlineData("/api/orders")]
    [InlineData("/api/v1/orders")]
    public async Task Given_MissingToken_When_Cancelling_Then_ReturnsUnauthorizedWithoutChanges(string route)
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(IntegrationTestData.OrderNow));
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        var order = await IntegrationTestData.SeedOrderAsync(factory, seed);
        var before = await IntegrationTestData.ReadOrderStateAsync(factory);

        using var response = await client.PostAsync($"{route}/{order.Id}/cancel", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        await CampusCanteen.Api.Tests.IntegrationTests.IntegrationTestData.AssertProblemDetailsOrEmptyAsync(response);
        (await IntegrationTestData.ReadOrderStateAsync(factory)).Should().BeEquivalentTo(before);
    }

    [Theory]
    [InlineData(8, 0)]
    [InlineData(8, 1)]
    public async Task Given_TimeAtOrAfterDeadline_When_Cancelling_Then_ReturnsConflictWithoutRestoringStock(int hour, int minute)
    {
        var clock = new ManualTimeProvider(IntegrationTestData.OrderNow);
        using var factory = new SqliteWebApplicationFactory(clock);
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        var order = await IntegrationTestData.SeedOrderAsync(factory, seed);
        IntegrationTestData.AuthenticateAs(factory, client, seed.StudentId);
        clock.SetUtcNow(new DateTimeOffset(2026, 11, 3, hour, minute, 0, TimeSpan.Zero));
        var before = await IntegrationTestData.ReadOrderStateAsync(factory);

        using var response = await client.PostAsync($"/api/orders/{order.Id}/cancel", null);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be(
            "Orders can only be cancelled before 10:00 on the menu date.");
        (await IntegrationTestData.ReadOrderStateAsync(factory)).Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task Given_AlreadyCancelledOrder_When_Cancelling_Then_ReturnsConflictWithoutDoubleRestitution()
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(IntegrationTestData.OrderNow));
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        var order = await IntegrationTestData.SeedOrderAsync(factory, seed, status: OrderStatus.Cancelled);
        IntegrationTestData.AuthenticateAs(factory, client, seed.StudentId);
        var before = await IntegrationTestData.ReadOrderStateAsync(factory);

        using var response = await client.PostAsync($"/api/orders/{order.Id}/cancel", null);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be("Only a placed order can change status.");
        (await IntegrationTestData.ReadOrderStateAsync(factory)).Should().BeEquivalentTo(before);
    }
}
