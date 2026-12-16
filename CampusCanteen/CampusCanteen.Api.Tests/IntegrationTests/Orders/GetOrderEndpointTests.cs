using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Features.Orders.GetOrders;
using CampusCanteen.Api.Tests.Fakes;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.IntegrationTests.Orders;

public sealed class GetOrderEndpointTests
{
    [Theory]
    [InlineData("/api/orders")]
    [InlineData("/api/v1/orders")]
    public async Task Given_ExistingOrder_When_GettingOrder_Then_ReturnsOrderWithoutChangingDatabase(string route)
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(IntegrationTestData.OrderNow.AddHours(3)));
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        var order = await IntegrationTestData.SeedOrderAsync(factory, seed);
        IntegrationTestData.AuthenticateAs(factory, client, seed.StudentId);
        var before = await IntegrationTestData.ReadOrderStateAsync(factory);

        using var response = await client.GetAsync($"{route}/{order.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetOrderResponse>();
        var menuItemId = (await IntegrationTestData.ReadMenuItemsAsync(factory)).Single().Id;
        body.Should().BeEquivalentTo(new GetOrderResponse(order.Id, seed.StudentId, seed.MenuId,
            order.MenuDate, seed.Pickup, seed.Pickup.AddMinutes(15), order.PlacedAt,
            "Placed", 25m, [new GetOrderLineResponse(seed.EntryId, 2, 12.50m, "Soup", menuItemId)], order.PickupCode));
        (await IntegrationTestData.ReadOrderStateAsync(factory)).Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task Given_UnknownOrder_When_GettingOrder_Then_ReturnsNotFoundWithoutChanges()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, Guid.NewGuid());
        var before = await IntegrationTestData.ReadOrderStateAsync(factory);

        using var response = await client.GetAsync($"/api/orders/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be("Comanda nu există.");
        (await IntegrationTestData.ReadOrderStateAsync(factory)).Should().BeEquivalentTo(before);
    }

    [Theory]
    [InlineData("/api/orders")]
    [InlineData("/api/v1/orders")]
    public async Task Given_OtherStudentsOrder_When_GettingOrder_Then_ReturnsNotFoundWithoutChanges(string route)
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(IntegrationTestData.OrderNow));
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        var order = await IntegrationTestData.SeedOrderAsync(factory, seed);
        IntegrationTestData.AuthenticateAs(factory, client, Guid.NewGuid());
        var before = await IntegrationTestData.ReadOrderStateAsync(factory);

        using var response = await client.GetAsync($"{route}/{order.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be("Comanda nu există.");
        (await IntegrationTestData.ReadOrderStateAsync(factory)).Should().BeEquivalentTo(before);
    }

    [Theory]
    [InlineData("/api/orders")]
    [InlineData("/api/v1/orders")]
    public async Task Given_MissingToken_When_GettingOrder_Then_ReturnsUnauthorizedWithoutChanges(string route)
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(IntegrationTestData.OrderNow));
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        var order = await IntegrationTestData.SeedOrderAsync(factory, seed);
        var before = await IntegrationTestData.ReadOrderStateAsync(factory);

        using var response = await client.GetAsync($"{route}/{order.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        await CampusCanteen.Api.Tests.IntegrationTests.IntegrationTestData.AssertProblemDetailsOrEmptyAsync(response);
        (await IntegrationTestData.ReadOrderStateAsync(factory)).Should().BeEquivalentTo(before);
    }
}
