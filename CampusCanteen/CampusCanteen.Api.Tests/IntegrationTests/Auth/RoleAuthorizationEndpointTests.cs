using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Features.KitchenStock;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.IntegrationTests.Auth;

public class RoleAuthorizationEndpointTests
{
    private static readonly string Id = Guid.NewGuid().ToString();

    // Method, route and a role that must be refused for each protected canteen route.
    public static TheoryData<string, string, UserRole> ProtectedRoutes => new()
    {
        { "POST", "/api/v1/menu-items", UserRole.Student },
        { "POST", "/api/menu-items", UserRole.KitchenStaff },
        { "PUT", $"/api/v1/menu-items/{Id}", UserRole.Student },
        { "DELETE", $"/api/v1/menu-items/{Id}", UserRole.KitchenStaff },
        { "POST", "/api/v1/daily-menus", UserRole.Student },
        { "PUT", $"/api/v1/daily-menus/{Id}", UserRole.KitchenStaff },
        { "DELETE", $"/api/daily-menus/{Id}", UserRole.Student },
        { "POST", $"/api/v1/daily-menus/{Id}/publish", UserRole.KitchenStaff },
        { "PUT", "/api/pickup-windows/capacity", UserRole.Student },
        { "GET", "/api/v1/reports/orders", UserRole.KitchenStaff },
        { "GET", "/api/reports/orders", UserRole.Student },
        { "GET", "/api/v1/kitchen/orders", UserRole.Student },
        { "GET", "/api/v1/kitchen/stock/low?date=2026-12-07", UserRole.Student },
        { "GET", "/api/kitchen/orders/summary", UserRole.CanteenAdmin },
        { "PATCH", $"/api/v1/kitchen/orders/{Id}/picked-up", UserRole.CanteenAdmin },
        { "PATCH", $"/api/v1/kitchen/orders/{Id}/no-show", UserRole.Student },
        { "POST", "/api/v1/waitlist", UserRole.KitchenStaff },
        { "DELETE", "/api/v1/waitlist", UserRole.CanteenAdmin }
    };

    [Theory]
    [MemberData(nameof(ProtectedRoutes))]
    public async Task Given_NoToken_When_CallingProtectedRoute_Then_ReturnsUnauthorizedAndKeepsDatabaseEmpty(
        string method, string route, UserRole _)
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();

        using var response = await client.SendAsync(CreateRequest(method, route));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        await CampusCanteen.Api.Tests.IntegrationTests.IntegrationTestData.AssertProblemDetailsOrEmptyAsync(response);
        (await IntegrationTestData.ReadMenuItemsAsync(factory)).Should().BeEmpty();
        (await IntegrationTestData.ReadDailyMenusAsync(factory)).Should().BeEmpty();
        (await IntegrationTestData.ReadPickupWindowsAsync(factory)).Should().BeEmpty();
    }

    [Theory]
    [MemberData(nameof(ProtectedRoutes))]
    public async Task Given_WrongRole_When_CallingProtectedRoute_Then_ReturnsForbiddenAndKeepsDatabaseEmpty(
        string method, string route, UserRole wrongRole)
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, wrongRole);

        using var response = await client.SendAsync(CreateRequest(method, route));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        await CampusCanteen.Api.Tests.IntegrationTests.IntegrationTestData.AssertProblemDetailsOrEmptyAsync(response);
        (await IntegrationTestData.ReadMenuItemsAsync(factory)).Should().BeEmpty();
        (await IntegrationTestData.ReadDailyMenusAsync(factory)).Should().BeEmpty();
        (await IntegrationTestData.ReadPickupWindowsAsync(factory)).Should().BeEmpty();
    }

    [Fact]
    public async Task Given_KitchenStaff_When_CallingLowStockRoute_Then_ReturnsOk()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);

        using var response = await client.GetAsync("/api/v1/kitchen/stock/low?date=2026-12-07");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<LowStockResponse>();
        body.Should().NotBeNull();
        body!.Threshold.Should().BeGreaterThan(0);
        body.Items.Should().BeEmpty();
        factory.CreateScopedService<CampusCanteenDbContext>().DailyMenus.Should().BeEmpty();
    }

    // Authorization runs before body binding, so an empty JSON object is enough for write routes.
    private static HttpRequestMessage CreateRequest(string method, string route) =>
        new(new HttpMethod(method), route)
        {
            Content = method == "GET" ? null : JsonContent.Create(new { })
        };
}
