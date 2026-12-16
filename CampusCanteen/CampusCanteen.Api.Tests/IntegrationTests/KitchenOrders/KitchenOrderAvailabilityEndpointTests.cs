using CampusCanteen.Api.Domain.Auth;
using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Tests.Fakes;
using CampusCanteen.Api.Tests.Features.KitchenOrders;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;

namespace CampusCanteen.Api.Tests.IntegrationTests.KitchenOrders;

public class KitchenOrderAvailabilityEndpointTests
{
    [Theory]
    [InlineData("/api/v1/kitchen/orders")]
    [InlineData("/api/v1/kitchen/orders/summary")]
    [InlineData("/api/kitchen/orders")]
    [InlineData("/api/kitchen/orders/summary")]
    public async Task Given_ConfiguredWindowWithoutOrders_When_QueryingKitchen_Then_ReturnsEmptyDataFromSqlite(string route)
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);
        var (_, menu, _) = await KitchenOrderHttpTestData.SeedAsync(factory);

        using var response = await client.GetAsync(route + KitchenOrderHttpTestData.Query(KitchenOrderTestData.StartsAt));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var body = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        body.RootElement.EnumerateObject().Single(property => property.Value.ValueKind == System.Text.Json.JsonValueKind.Array)
            .Value.GetArrayLength().Should().Be(0);
        (await IntegrationTestData.ReadDailyMenusAsync(factory)).Should().ContainSingle()
            .Which.Should().BeEquivalentTo(menu);
    }

    [Theory]
    [InlineData("/api/v1/kitchen/orders")]
    [InlineData("/api/v1/kitchen/orders/summary")]
    [InlineData("/api/kitchen/orders")]
    [InlineData("/api/kitchen/orders/summary")]
    public async Task Given_OrderStorageButUnknownWindow_When_QueryingKitchen_Then_ReturnsNotFound(string route)
    {
        using var parent = new SqliteWebApplicationFactory();
        var reader = new FakeOrderReadRepository();
        using var factory = KitchenOrderHttpTestData.WithOrders(parent, reader);
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);
        var (_, menu, _) = await KitchenOrderHttpTestData.SeedAsync(factory);

        using var response = await client.GetAsync(route + KitchenOrderHttpTestData.Query(KitchenOrderTestData.StartsAt.AddMinutes(30)));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        await CampusCanteen.Api.Tests.IntegrationTests.IntegrationTestData.AssertProblemDetailsOrEmptyAsync(response);
        (await KitchenOrderHttpTestData.ReadStockAsync(factory, menu.Id)).Should().Be(100);
        reader.Orders.Should().BeEmpty();
    }

    [Theory]
    [InlineData("/api/v1/kitchen/orders")]
    [InlineData("/api/v1/kitchen/orders/summary")]
    public async Task Given_DefaultWindowStart_When_QueryingKitchen_Then_ReturnsBadRequest(string route)
    {
        using var parent = new SqliteWebApplicationFactory();
        var reader = new FakeOrderReadRepository();
        using var factory = KitchenOrderHttpTestData.WithOrders(parent, reader);
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);
        var (_, menu, _) = await KitchenOrderHttpTestData.SeedAsync(factory);

        using var response = await client.GetAsync(route + KitchenOrderHttpTestData.Query(default));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be("Pickup window start is required.");
        (await KitchenOrderHttpTestData.ReadStockAsync(factory, menu.Id)).Should().Be(100);
        reader.Orders.Should().BeEmpty();
    }

    [Theory]
    [InlineData("/api/v1/kitchen/orders")]
    [InlineData("/api/v1/kitchen/orders/summary")]
    public async Task Given_OrderReferencingUnavailableMenu_When_QueryingKitchen_Then_ReturnsConflictWithoutChangingStock(string route)
    {
        using var parent = new SqliteWebApplicationFactory();
        var reader = new FakeOrderReadRepository();
        using var factory = KitchenOrderHttpTestData.WithOrders(parent, reader);
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);
        var (item, storedMenu, window) = await KitchenOrderHttpTestData.SeedAsync(factory);
        var unavailableMenu = KitchenOrderTestData.CreateMenu(item);
        var order = KitchenOrderTestData.CreateOrder(unavailableMenu, window);
        reader.Seed(order);

        using var response = await client.GetAsync(route + KitchenOrderHttpTestData.Query(window.StartsAt));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.Content.ReadFromJsonAsync<string>())
            .Should().Be("A daily menu referenced by an order is unavailable.");
        (await KitchenOrderHttpTestData.ReadStockAsync(factory, storedMenu.Id)).Should().Be(100);
        reader.Orders.Should().ContainSingle().Which.Should().BeSameAs(order);
    }

}
