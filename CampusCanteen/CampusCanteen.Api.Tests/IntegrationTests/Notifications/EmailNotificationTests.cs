using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Domain.StudentProfiles;
using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Tests.Fakes;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace CampusCanteen.Api.Tests.IntegrationTests.Notifications;

public sealed class EmailNotificationTests
{
    [Fact]
    public async Task Given_VerifiedStudentWithNotificationsEnabled_When_OrderChanges_Then_SendsEmailForEachNotification()
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(IntegrationTestData.OrderNow));
        using var client = factory.CreateClient();
        var account = await IntegrationTestData.SeedAccountAsync(factory);
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory, studentId: account.Id);
        IntegrationTestData.AuthenticateAs(factory, client, account.Id);
        var request = new PlaceOrderRequest(seed.MenuId, seed.Pickup,
            seed.Pickup.AddMinutes(15), [new(seed.EntryId, 1)]);

        using var placed = await client.PostAsJsonAsync("/api/v1/orders", request);
        placed.StatusCode.Should().Be(HttpStatusCode.Created);
        var order = (await placed.Content.ReadFromJsonAsync<PlaceOrderResponse>())!;
        var placedEmail = await factory.Emails.ReadNextAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));

        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);
        using var ready = await client.PatchAsync($"/api/v1/kitchen/orders/{order.OrderId}/ready", null);
        ready.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var readyEmail = await factory.Emails.ReadNextAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
        var notifications = await factory.CreateScopedService<CampusCanteenDbContext>()
            .OrderNotifications.AsNoTracking().OrderBy(item => item.OrderVersion).ToListAsync();

        placedEmail.To.Should().Be(account.Email);
        var reference = order.OrderId.ToString("N")[..8].ToUpperInvariant();
        placedEmail.Subject.Should().Contain(reference);
        placedEmail.Subject.Should().Contain("a fost înregistrată");
        placedEmail.Body.Should().Contain("Comanda ta a fost plasata.");
        placedEmail.Body.Should().Contain("Am înregistrat comanda și am rezervat porțiile în stoc.");
        placedEmail.Body.Should().Contain($"Referință: {reference}");
        placedEmail.Body.Should().Contain(
            $"Data ridicării: {seed.Pickup.ToString("dddd, d MMMM yyyy", CultureInfo.GetCultureInfo("ro-RO"))}");
        placedEmail.Body.Should().Contain(
            $"Interval de ridicare: {seed.Pickup:HH:mm}–{seed.Pickup.AddMinutes(15):HH:mm}");
        placedEmail.Body.Should().Contain("Porții: 1");
        placedEmail.Body.Should().Contain("Total: 12,50 lei");
        readyEmail.To.Should().Be(account.Email);
        readyEmail.Body.Should().Contain("Comanda ta este gata de ridicare.");
        readyEmail.Body.Should().Contain("Comanda este pregătită.");
        notifications.Select(item => item.Status).Should().Equal(OrderStatus.Placed, OrderStatus.Ready);
    }

    [Fact]
    public async Task Given_NotificationsDisabled_When_PlacingOrder_Then_DoesNotCreateInAppOrEmailNotification()
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(IntegrationTestData.OrderNow));
        using var client = factory.CreateClient();
        var account = await IntegrationTestData.SeedAccountAsync(factory);
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory, studentId: account.Id);
        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        db.StudentProfiles.Add(StudentProfile.Create(account.Id,
            new StudentProfileData("Ana", null, false, false, false, false)).Value);
        await db.SaveChangesAsync();
        IntegrationTestData.AuthenticateAs(factory, client, account.Id);
        var request = new PlaceOrderRequest(seed.MenuId, seed.Pickup,
            seed.Pickup.AddMinutes(15), [new(seed.EntryId, 1)]);

        using var placed = await client.PostAsJsonAsync("/api/v1/orders", request);

        placed.StatusCode.Should().Be(HttpStatusCode.Created);
        var verify = factory.CreateScopedService<CampusCanteenDbContext>();
        (await verify.OrderNotifications.CountAsync()).Should().Be(0);
        (await verify.EmailDeliveries.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Given_UnverifiedStudent_When_PlacingOrder_Then_KeepsInAppNotificationButDoesNotQueueEmail()
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(IntegrationTestData.OrderNow));
        using var client = factory.CreateClient();
        var account = await IntegrationTestData.SeedAccountAsync(factory, verified: false);
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory, studentId: account.Id);
        IntegrationTestData.AuthenticateAs(factory, client, account.Id);
        var request = new PlaceOrderRequest(seed.MenuId, seed.Pickup,
            seed.Pickup.AddMinutes(15), [new(seed.EntryId, 1)]);

        using var placed = await client.PostAsJsonAsync("/api/v1/orders", request);

        placed.StatusCode.Should().Be(HttpStatusCode.Created);
        var verify = factory.CreateScopedService<CampusCanteenDbContext>();
        (await verify.OrderNotifications.CountAsync()).Should().Be(1);
        (await verify.EmailDeliveries.CountAsync()).Should().Be(0);
    }
}
