using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Features.Orders.GetOrders;
using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Api.Features.Orders.CancelOrder;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Tests.Fakes;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Tests.IntegrationTests.Orders;

public sealed class GetOrdersEndpointTests
{
    [Fact]
    public async Task Given_LegacyDateTextAndFractionalSeconds_When_PagingHistory_Then_OrdersByExactTimeWithoutChanges()
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(IntegrationTestData.OrderNow.AddHours(3)));
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory, stock: 20);
        var oldest = await IntegrationTestData.SeedOrderAsync(factory, seed);
        var middle = await IntegrationTestData.SeedOrderAsync(factory, seed, IntegrationTestData.OrderNow.AddTicks(1));
        var latest = await IntegrationTestData.SeedOrderAsync(factory, seed, IntegrationTestData.OrderNow.AddTicks(2));
        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        await db.Database.ExecuteSqlAsync(
            $"UPDATE Orders SET PlacedAt = {"2026-11-03 07:00:00+00:00"} WHERE Id = {oldest.Id}");
        await db.Database.ExecuteSqlAsync(
            $"UPDATE Orders SET PlacedAt = {"2026-11-03 07:00:00.0000001+00:00"} WHERE Id = {middle.Id}");
        IntegrationTestData.AuthenticateAs(factory, client, seed.StudentId);
        var before = await IntegrationTestData.ReadOrderStateAsync(factory);

        using var response = await client.GetAsync("/api/orders/mine?page=1&pageSize=2");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetOrdersResponse>();
        body!.TotalCount.Should().Be(3);
        body.Page.Should().Be(1);
        body.PageSize.Should().Be(2);
        body.StudentId.Should().Be(seed.StudentId);
        body.Orders.Select(order => order.OrderId).Should().Equal(latest.Id, middle.Id);
        body.Orders.Select(order => order.PlacedAt).Should().Equal(
            IntegrationTestData.OrderNow.AddTicks(2), IntegrationTestData.OrderNow.AddTicks(1));
        (await IntegrationTestData.ReadOrderStateAsync(factory)).Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task Given_NoOrders_When_GettingHistory_Then_ReturnsEmptyPageWithoutChanges()
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(IntegrationTestData.OrderNow.AddHours(3)));
        using var client = factory.CreateClient();
        var studentId = Guid.NewGuid();
        IntegrationTestData.AuthenticateAs(factory, client, studentId);
        var before = await IntegrationTestData.ReadOrderStateAsync(factory);

        using var response = await client.GetAsync("/api/v1/orders/mine");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetOrdersResponse>();
        body.Should().BeEquivalentTo(new GetOrdersResponse(studentId, [], 0, 1, 10));
        (await IntegrationTestData.ReadOrderStateAsync(factory)).Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task Given_MixedOrders_When_FilteringAndPagingHistory_Then_ReturnsOnlyStudentPageAndFilteredTotal()
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(IntegrationTestData.OrderNow.AddHours(3)));
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory, stock: 20);
        var first = await IntegrationTestData.SeedOrderAsync(factory, seed);
        await IntegrationTestData.SeedOrderAsync(factory, seed, IntegrationTestData.OrderNow.AddMinutes(1));
        await IntegrationTestData.SeedOrderAsync(factory, seed, status: OrderStatus.Cancelled);
        await IntegrationTestData.SeedOrderAsync(factory, seed with { StudentId = Guid.NewGuid() });
        IntegrationTestData.AuthenticateAs(factory, client, seed.StudentId);
        var before = await IntegrationTestData.ReadOrderStateAsync(factory);

        using var response = await client.GetAsync("/api/orders/mine?status=Placed&page=2&pageSize=1");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetOrdersResponse>();
        var menuItemId = (await IntegrationTestData.ReadMenuItemsAsync(factory)).Single().Id;
        body!.StudentId.Should().Be(seed.StudentId);
        body.TotalCount.Should().Be(2);
        body.Page.Should().Be(2);
        body.PageSize.Should().Be(1);
        body.Orders.Should().ContainSingle().Which.Should().BeEquivalentTo(new GetOrderResponse(
            first.Id, seed.StudentId, seed.MenuId, first.MenuDate, seed.Pickup, seed.Pickup.AddMinutes(15),
            first.PlacedAt, "Placed", 25m, [new GetOrderLineResponse(seed.EntryId, 2, 12.50m, "Soup", menuItemId)], first.PickupCode));
        (await IntegrationTestData.ReadOrderStateAsync(factory)).Should().BeEquivalentTo(before);
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=101")]
    [InlineData("page=2147483647&pageSize=100")]
    public async Task Given_InvalidPagination_When_GettingHistory_Then_ReturnsBadRequestWithoutChanges(string parameters)
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, Guid.NewGuid());
        var before = await IntegrationTestData.ReadOrderStateAsync(factory);

        using var response = await client.GetAsync($"/api/orders/mine?{parameters}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be(
            "Page must be positive and PageSize must be between 1 and 100; the offset must fit in an integer.");
        (await IntegrationTestData.ReadOrderStateAsync(factory)).Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task Given_InvalidStatus_When_GettingHistory_Then_ReturnsBadRequestWithoutChanges()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, Guid.NewGuid());
        var before = await IntegrationTestData.ReadOrderStateAsync(factory);

        using var response = await client.GetAsync("/api/orders/mine?status=999");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be("The order status is invalid.");
        (await IntegrationTestData.ReadOrderStateAsync(factory)).Should().BeEquivalentTo(before);
    }

    [Theory]
    [InlineData("/api/orders/mine")]
    [InlineData("/api/v1/orders/mine")]
    public async Task Given_MissingToken_When_GettingHistory_Then_ReturnsUnauthorizedWithoutChanges(string route)
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        await IntegrationTestData.SeedOrderAsync(factory, seed);
        var before = await IntegrationTestData.ReadOrderStateAsync(factory);

        using var response = await client.GetAsync(route);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        await CampusCanteen.Api.Tests.IntegrationTests.IntegrationTestData.AssertProblemDetailsOrEmptyAsync(response);
        (await IntegrationTestData.ReadOrderStateAsync(factory)).Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task Given_OnlyOtherStudentsOrders_When_GettingHistory_Then_ReturnsEmptyPageWithoutChanges()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        await IntegrationTestData.SeedOrderAsync(factory, seed);
        var otherStudentId = Guid.NewGuid();
        IntegrationTestData.AuthenticateAs(factory, client, otherStudentId);
        var before = await IntegrationTestData.ReadOrderStateAsync(factory);

        using var response = await client.GetAsync("/api/v1/orders/mine");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetOrdersResponse>();
        body.Should().BeEquivalentTo(new GetOrdersResponse(otherStudentId, [], 0, 1, 10));
        (await IntegrationTestData.ReadOrderStateAsync(factory)).Should().BeEquivalentTo(before);
    }
}
