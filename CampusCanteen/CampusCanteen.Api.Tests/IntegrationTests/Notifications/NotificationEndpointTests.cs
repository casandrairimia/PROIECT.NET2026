using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Domain.StudentProfiles;
using CampusCanteen.Api.Features.Notifications.GetNotifications;
using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Tests.Fakes;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Tests.IntegrationTests.Notifications;

public sealed class NotificationEndpointTests
{
    private const string Route = "/api/v1/student/notifications";

    [Fact]
    public async Task Given_NewOrder_When_ListingAndReading_Then_ReturnsOwnNotificationAndPreservesFirstReadTime()
    {
        var clock = new ManualTimeProvider(IntegrationTestData.OrderNow);
        using var factory = new SqliteWebApplicationFactory(clock);
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        IntegrationTestData.AuthenticateAs(factory, client, seed.StudentId);
        var request = new PlaceOrderRequest(seed.MenuId, seed.Pickup, seed.Pickup.AddMinutes(15), [new(seed.EntryId, 2)]);
        using var placed = await client.PostAsJsonAsync("/api/v1/orders", request);
        placed.StatusCode.Should().Be(HttpStatusCode.Created);
        var order = (await placed.Content.ReadFromJsonAsync<PlaceOrderResponse>())!;

        using var listed = await client.GetAsync(Route);
        var body = (await listed.Content.ReadFromJsonAsync<GetNotificationsResponse>())!;
        var notification = body.Items.Should().ContainSingle().Which;
        using var marked = await client.PatchAsync($"{Route}/{notification.Id}/read", null);
        clock.SetUtcNow(IntegrationTestData.OrderNow.AddMinutes(1));
        using var repeated = await client.PatchAsync($"{Route}/{notification.Id}/read", null);

        listed.StatusCode.Should().Be(HttpStatusCode.OK);
        body.TotalCount.Should().Be(1);
        body.UnreadCount.Should().Be(1);
        notification.OrderId.Should().Be(order.OrderId);
        notification.Status.Should().Be("Placed");
        notification.Message.Should().Be("Comanda ta a fost plasata.");
        notification.CreatedAt.Should().Be(IntegrationTestData.OrderNow);
        notification.ReadAt.Should().BeNull();
        marked.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await CampusCanteen.Api.Tests.IntegrationTests.IntegrationTestData.AssertProblemDetailsOrEmptyAsync(marked);
        repeated.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        var stored = await db.OrderNotifications.AsNoTracking().SingleAsync();
        stored.ReadAt.Should().Be(IntegrationTestData.OrderNow);
        var after = (await client.GetFromJsonAsync<GetNotificationsResponse>(Route))!;
        after.UnreadCount.Should().Be(0);
        (await db.Orders.AsNoTracking().SingleAsync()).Status.Should().Be(OrderStatus.Placed);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Given_ProfilePreference_When_PlacingAndCancelling_Then_RespectsCurrentPreference(bool enabled)
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(IntegrationTestData.OrderNow));
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        db.StudentProfiles.Add(StudentProfile.Create(seed.StudentId,
            new StudentProfileData("Ana", null, false, false, false, enabled, [])).Value);
        await db.SaveChangesAsync();
        IntegrationTestData.AuthenticateAs(factory, client, seed.StudentId);
        var request = new PlaceOrderRequest(seed.MenuId, seed.Pickup, seed.Pickup.AddMinutes(15), [new(seed.EntryId, 1)]);

        using var placed = await client.PostAsJsonAsync("/api/v1/orders", request);
        var order = (await placed.Content.ReadFromJsonAsync<PlaceOrderResponse>())!;
        using var cancelled = await client.PostAsync($"/api/v1/orders/{order.OrderId}/cancel", null);

        placed.StatusCode.Should().Be(HttpStatusCode.Created);
        cancelled.StatusCode.Should().Be(HttpStatusCode.OK);
        var verify = factory.CreateScopedService<CampusCanteenDbContext>();
        var statuses = await verify.OrderNotifications.AsNoTracking().Select(value => value.Status).ToListAsync();
        statuses.Should().BeEquivalentTo(enabled ? [OrderStatus.Placed, OrderStatus.Cancelled] : Array.Empty<OrderStatus>());
        (await verify.Orders.AsNoTracking().SingleAsync()).Status.Should().Be(OrderStatus.Cancelled);
    }

    [Theory]
    [InlineData("ready", OrderStatus.Ready)]
    [InlineData("no-show", OrderStatus.NoShow)]
    public async Task Given_ActiveOrder_When_StaffChangesStatus_Then_AddsOneNotificationAndRefusesDuplicate(string action, OrderStatus status)
    {
        var clock = new ManualTimeProvider(IntegrationTestData.OrderNow);
        using var factory = new SqliteWebApplicationFactory(clock);
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        var order = await IntegrationTestData.SeedOrderAsync(factory, seed);
        IntegrationTestData.AuthenticateAs(factory, client, CampusCanteen.Api.Domain.Auth.UserRole.KitchenStaff);
        clock.SetUtcNow(seed.Pickup.AddMinutes(15));

        using var changed = await client.PatchAsync($"/api/v1/kitchen/orders/{order.Id}/{action}", null);
        using var repeated = await client.PatchAsync($"/api/v1/kitchen/orders/{order.Id}/{action}", null);

        changed.StatusCode.Should().Be(HttpStatusCode.NoContent);
        repeated.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        var notifications = await db.OrderNotifications.AsNoTracking().OrderBy(value => value.OrderVersion).ToListAsync();
        notifications.Select(value => value.Status).Should().Equal(OrderStatus.Placed, status);
        notifications.Select(value => value.OrderVersion).Should().Equal(0L, 1L);
        notifications.Should().OnlyContain(value => value.StudentId == seed.StudentId && value.ReadAt == null);
        (await db.DailyMenus.Include(value => value.Entries).SingleAsync()).Entries.Single().AvailableStock.Should().Be(3);
    }

    [Fact]
    public async Task Given_TwoStudents_When_ListingAndMarking_Then_OnlyOwnerCanAccessNotifications()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        await IntegrationTestData.SeedOrderAsync(factory, seed);
        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        var own = await db.OrderNotifications.AsNoTracking().SingleAsync();
        IntegrationTestData.AuthenticateAs(factory, client, Guid.NewGuid());

        using var listed = await client.GetAsync($"{Route}?studentId={seed.StudentId}");
        using var marked = await client.PatchAsync($"{Route}/{own.Id}/read", null);

        listed.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = (await listed.Content.ReadFromJsonAsync<GetNotificationsResponse>())!;
        body.Items.Should().BeEmpty();
        body.UnreadCount.Should().Be(0);
        marked.StatusCode.Should().Be(HttpStatusCode.NotFound);
        await CampusCanteen.Api.Tests.IntegrationTests.IntegrationTestData.AssertProblemDetailsOrEmptyAsync(marked);
        (await factory.CreateScopedService<CampusCanteenDbContext>().OrderNotifications.AsNoTracking().SingleAsync()).ReadAt.Should().BeNull();
    }

    [Fact]
    public async Task Given_NoToken_When_AccessingNotifications_Then_RejectsBothOperations()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();

        using var listed = await client.GetAsync(Route);
        using var marked = await client.PatchAsync($"{Route}/{Guid.NewGuid()}/read", null);

        listed.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        marked.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await factory.CreateScopedService<CampusCanteenDbContext>().OrderNotifications.CountAsync()).Should().Be(0);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    [InlineData(int.MaxValue, 100)]
    public async Task Given_InvalidPagination_When_Listing_Then_ReturnsBadRequest(int page, int pageSize)
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, Guid.NewGuid());

        using var response = await client.GetAsync($"{Route}?page={page}&pageSize={pageSize}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await factory.CreateScopedService<CampusCanteenDbContext>().OrderNotifications.CountAsync()).Should().Be(0);
    }

    [Theory]
    [InlineData("00000000-0000-0000-0000-000000000000", HttpStatusCode.BadRequest)]
    [InlineData("ac142fba-363f-4ca8-b117-362f1f7cb5e2", HttpStatusCode.NotFound)]
    public async Task Given_InvalidOrUnknownNotification_When_MarkingRead_Then_ReturnsExpectedError(string id, HttpStatusCode status)
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, Guid.NewGuid());

        using var response = await client.PatchAsync($"{Route}/{id}/read", null);

        response.StatusCode.Should().Be(status);
        (await factory.CreateScopedService<CampusCanteenDbContext>().OrderNotifications.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Given_MultipleNotifications_When_Paging_Then_ReportsTotalUnreadAcrossPages()
    {
        var clock = new ManualTimeProvider(IntegrationTestData.OrderNow);
        using var factory = new SqliteWebApplicationFactory(clock);
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        var order = await IntegrationTestData.SeedOrderAsync(factory, seed);
        clock.SetUtcNow(seed.Pickup.AddMinutes(10));
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);
        using var changed = await client.PostAsJsonAsync("/api/v1/kitchen/orders/confirm-pickup", new CampusCanteen.Api.Features.KitchenOrders.PickupCode.PickupCodeRequest(order.PickupCode!));
        changed.StatusCode.Should().Be(HttpStatusCode.OK);
        IntegrationTestData.AuthenticateAs(factory, client, seed.StudentId);

        var first = (await client.GetFromJsonAsync<GetNotificationsResponse>($"{Route}?page=1&pageSize=1"))!;
        var second = (await client.GetFromJsonAsync<GetNotificationsResponse>($"{Route}?page=2&pageSize=1"))!;

        first.Items.Should().ContainSingle().Which.Status.Should().Be("PickedUp");
        second.Items.Should().ContainSingle().Which.Status.Should().Be("Placed");
        first.UnreadCount.Should().Be(2);
        second.UnreadCount.Should().Be(2);
        first.TotalCount.Should().Be(2);
        first.PageSize.Should().Be(1);
        second.Page.Should().Be(2);
    }
}
