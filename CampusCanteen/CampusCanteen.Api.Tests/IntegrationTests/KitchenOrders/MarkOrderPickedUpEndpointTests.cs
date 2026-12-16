using CampusCanteen.Api.Domain.Auth;
using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Tests.Fakes;
using CampusCanteen.Api.Tests.Features.KitchenOrders;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;

namespace CampusCanteen.Api.Tests.IntegrationTests.KitchenOrders;

public class MarkOrderPickedUpEndpointTests
{
    [Theory]
    [InlineData("/api/v1/kitchen/orders")]
    [InlineData("/api/kitchen/orders")]
    public async Task Given_PlacedOrder_When_Marking_Then_ReturnsNoContentAndChangesOnlyOrderStatus(string route)
    {
        using var parent = new SqliteWebApplicationFactory();
        var repository = new FakeOrderRepository();
        using var factory = KitchenOrderHttpTestData.WithOrderUpdates(parent, repository,
            new ManualTimeProvider(KitchenOrderTestData.StartsAt.AddMinutes(15)));
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);
        var (_, storedMenu, window) = await KitchenOrderHttpTestData.SeedAsync(factory);
        var order = KitchenOrderTestData.CreateOrder(storedMenu, window);
        await repository.AddAsync(order);

        using var response = await client.PatchAsync($"{route}/{order.Id}/picked-up", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await CampusCanteen.Api.Tests.IntegrationTests.IntegrationTestData.AssertProblemDetailsOrEmptyAsync(response);
        repository.Orders.Should().ContainSingle().Which.Status.Should().Be(OrderStatus.PickedUp);
        order.Version.Should().Be(1);
        order.TotalPrice.Should().Be(12m);
        order.Lines.Should().ContainSingle().Which.Quantity.Should().Be(1);
        (await KitchenOrderHttpTestData.ReadStockAsync(factory, storedMenu.Id)).Should().Be(100);
        window.BookedCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_UnknownOrder_When_Marking_Then_ReturnsNotFound()
    {
        using var parent = new SqliteWebApplicationFactory();
        var repository = new FakeOrderRepository();
        using var factory = KitchenOrderHttpTestData.WithOrderUpdates(parent, repository, new ManualTimeProvider(KitchenOrderTestData.StartsAt));
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);
        var (_, menu, _) = await KitchenOrderHttpTestData.SeedAsync(factory);

        using var response = await client.PatchAsync($"/api/v1/kitchen/orders/{Guid.NewGuid()}/picked-up", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        await CampusCanteen.Api.Tests.IntegrationTests.IntegrationTestData.AssertProblemDetailsOrEmptyAsync(response);
        repository.Orders.Should().BeEmpty();
        (await KitchenOrderHttpTestData.ReadStockAsync(factory, menu.Id)).Should().Be(100);
    }

    [Fact]
    public async Task Given_EmptyId_When_Marking_Then_ReturnsBadRequest()
    {
        using var parent = new SqliteWebApplicationFactory();
        var repository = new FakeOrderRepository();
        using var factory = KitchenOrderHttpTestData.WithOrderUpdates(parent, repository, new ManualTimeProvider(KitchenOrderTestData.StartsAt));
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);
        var (_, menu, _) = await KitchenOrderHttpTestData.SeedAsync(factory);

        using var response = await client.PatchAsync($"/api/v1/kitchen/orders/{Guid.Empty}/picked-up", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be("Order ID cannot be empty.");
        repository.Orders.Should().BeEmpty();
        (await KitchenOrderHttpTestData.ReadStockAsync(factory, menu.Id)).Should().Be(100);
    }

    [Theory]
    [InlineData(OrderStatus.Cancelled)]
    [InlineData(OrderStatus.PickedUp)]
    [InlineData(OrderStatus.NoShow)]
    public async Task Given_FinalStatus_When_Marking_Then_ReturnsConflictAndKeepsOrder(OrderStatus status)
    {
        using var parent = new SqliteWebApplicationFactory();
        var repository = new FakeOrderRepository();
        using var factory = KitchenOrderHttpTestData.WithOrderUpdates(parent, repository,
            new ManualTimeProvider(KitchenOrderTestData.StartsAt.AddMinutes(15)));
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);
        var (_, storedMenu, window) = await KitchenOrderHttpTestData.SeedAsync(factory);
        var order = KitchenOrderTestData.CreateOrder(storedMenu, window, status);
        await repository.AddAsync(order);

        using var response = await client.PatchAsync($"/api/v1/kitchen/orders/{order.Id}/picked-up", null);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be("Only a placed order can change status.");
        order.Status.Should().Be(status);
        order.Version.Should().Be(1);
        (await KitchenOrderHttpTestData.ReadStockAsync(factory, storedMenu.Id)).Should().Be(100);
    }

    [Theory]
    [InlineData("/api/v1/kitchen/orders")]
    [InlineData("/api/kitchen/orders")]
    public async Task Given_EmptyDatabase_When_Marking_Then_ReturnsNotFound(string route)
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);
        var (_, menu, _) = await KitchenOrderHttpTestData.SeedAsync(factory);

        using var response = await client.PatchAsync($"{route}/{Guid.NewGuid()}/picked-up", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        await CampusCanteen.Api.Tests.IntegrationTests.IntegrationTestData.AssertProblemDetailsOrEmptyAsync(response);
        (await KitchenOrderHttpTestData.ReadStockAsync(factory, menu.Id)).Should().Be(100);
    }
}
