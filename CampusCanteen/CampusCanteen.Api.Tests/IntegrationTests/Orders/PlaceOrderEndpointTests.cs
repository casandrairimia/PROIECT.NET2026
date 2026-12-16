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

namespace CampusCanteen.Api.Tests.IntegrationTests.Orders;

public sealed class PlaceOrderEndpointTests
{
    [Fact]
    public async Task MatchingAllergenRequiresConfirmationBeforeReservingTheOrder()
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(IntegrationTestData.OrderNow));
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        var account = new StudentAccount("allergens@student.uaic.ro", "unused-test-hash");
        var profile = StudentProfile.Create(account.Id,
            new StudentProfileData("Ana Popescu", null, false, false, false, true, [" celery "])).Value;
        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        db.StudentAccounts.Add(account);
        db.StudentProfiles.Add(profile);
        await db.SaveChangesAsync();
        IntegrationTestData.AuthenticateAs(factory, client, account.Id);

        const string route = "/api/v1/orders";
        var order = new PlaceOrderRequest(seed.MenuId, seed.Pickup,
            seed.Pickup.AddMinutes(15), [new(seed.EntryId, 1)]);
        var before = await IntegrationTestData.ReadOrderStateAsync(factory);

        using var firstAttempt = await client.PostAsJsonAsync(route, order);
        firstAttempt.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var warning = (await firstAttempt.Content.ReadFromJsonAsync<AllergenWarning>())!;
        warning.Matches["Soup"].Should().Equal("Celery");
        warning.Confirmation.Should().NotBeNullOrEmpty();

        using var changedOrder = await client.PostAsJsonAsync(route,
            order with { Lines = [new(seed.EntryId, 2)], AllergenConfirmation = warning.Confirmation });
        changedOrder.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await IntegrationTestData.ReadOrderStateAsync(factory)).Should().BeEquivalentTo(before);

        using var confirmed = await client.PostAsJsonAsync(route,
            order with { AllergenConfirmation = warning.Confirmation });
        confirmed.StatusCode.Should().Be(HttpStatusCode.Created);
        var stored = await factory.CreateScopedService<CampusCanteenDbContext>().Orders.SingleAsync();
        stored.StudentId.Should().Be(account.Id);
    }

    [Theory]
    [InlineData("/api/orders")]
    [InlineData("/api/v1/orders")]
    public async Task Given_ValidRequest_When_PlacingOrder_Then_PersistsOrderStockAndBooking(string route)
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(IntegrationTestData.OrderNow));
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        IntegrationTestData.AuthenticateAs(factory, client, seed.StudentId);
        var request = new PlaceOrderRequest(seed.MenuId, seed.Pickup,
            seed.Pickup.AddMinutes(15), [new(seed.EntryId, 2)]);

        using var response = await client.PostAsJsonAsync(route, request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<PlaceOrderResponse>();
        body.Should().NotBeNull();
        body!.OrderId.Should().NotBeEmpty();
        response.Headers.Location!.OriginalString.Should().Be($"{route}/{body.OrderId}");
        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        var stored = await db.Orders.AsNoTracking().Include(o => o.Lines).Include(o => o.PickupWindow).SingleAsync();
        stored.Id.Should().Be(body.OrderId);
        stored.StudentId.Should().Be(seed.StudentId);
        stored.DailyMenuId.Should().Be(seed.MenuId);
        stored.Status.Should().Be(OrderStatus.Placed);
        stored.TotalPrice.Should().Be(25m);
        stored.PlacedAt.Should().Be(IntegrationTestData.OrderNow);
        stored.Lines.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            DailyMenuEntryId = seed.EntryId, Quantity = 2, UnitPrice = 12.50m, Subtotal = 25m
        });
        stored.PickupWindow.BookedCount.Should().Be(1);
        (await db.DailyMenus.AsNoTracking().Include(m => m.Entries).SingleAsync())
            .Entries.Should().ContainSingle().Which.AvailableStock.Should().Be(3);
    }

    [Fact]
    public async Task Given_BodyNamingAnotherStudent_When_PlacingOrder_Then_StoresOrderForAuthenticatedStudent()
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(IntegrationTestData.OrderNow));
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        IntegrationTestData.AuthenticateAs(factory, client, seed.StudentId);
        var request = new
        {
            StudentId = Guid.NewGuid(),
            DailyMenuId = seed.MenuId,
            PickupStartsAt = seed.Pickup,
            PickupEndsAt = seed.Pickup.AddMinutes(15),
            Lines = new[] { new { DailyMenuEntryId = seed.EntryId, Quantity = 2 } }
        };

        using var response = await client.PostAsJsonAsync("/api/v1/orders", request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<PlaceOrderResponse>();
        var stored = await factory.CreateScopedService<CampusCanteenDbContext>().Orders.AsNoTracking().SingleAsync();
        stored.Id.Should().Be(body!.OrderId);
        stored.StudentId.Should().Be(seed.StudentId);
    }

    [Theory]
    [InlineData("/api/orders", null)]
    [InlineData("/api/v1/orders", null)]
    [InlineData("/api/v1/orders", "invalid-token")]
    public async Task Given_MissingOrInvalidToken_When_PlacingOrder_Then_ReturnsUnauthorizedWithoutChanges(
        string route, string? token)
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(IntegrationTestData.OrderNow));
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        client.DefaultRequestHeaders.Authorization = token is null ? null : new("Bearer", token);
        var request = new PlaceOrderRequest(seed.MenuId, seed.Pickup,
            seed.Pickup.AddMinutes(15), [new(seed.EntryId, 2)]);
        var before = await IntegrationTestData.ReadOrderStateAsync(factory);

        using var response = await client.PostAsJsonAsync(route, request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        await CampusCanteen.Api.Tests.IntegrationTests.IntegrationTestData.AssertProblemDetailsOrEmptyAsync(response);
        (await IntegrationTestData.ReadOrderStateAsync(factory)).Should().BeEquivalentTo(before);
    }

    [Theory]
    [InlineData("menu", HttpStatusCode.NotFound, "Meniul nu există.")]
    [InlineData("window", HttpStatusCode.NotFound, "Intervalul de ridicare nu există.")]
    [InlineData("entry", HttpStatusCode.NotFound, "Entry not found in the daily menu.")]
    [InlineData("quantity", HttpStatusCode.BadRequest, "Quantity must be positive.")]
    [InlineData("end", HttpStatusCode.BadRequest, "Ora de final nu corespunde intervalului ales.")]
    [InlineData("empty", HttpStatusCode.BadRequest, "An order must contain at least one non-null line.")]
    [InlineData("nullLines", HttpStatusCode.BadRequest, "Comanda trebuie să conțină cel puțin un preparat.")]
    [InlineData("nullLine", HttpStatusCode.BadRequest, "Lista nu poate conține preparate nule.")]
    [InlineData("duplicate", HttpStatusCode.BadRequest, "Use one line per menu entry and increase its quantity instead.")]
    [InlineData("stock", HttpStatusCode.Conflict, "Insufficient stock.")]
    [InlineData("capacity", HttpStatusCode.Conflict, "The pickup window is full.")]
    [InlineData("unpublished", HttpStatusCode.Conflict, "Cannot reserve portions from an unpublished menu.")]
    public async Task Given_InvalidRequestOrUnavailableResources_When_PlacingOrder_Then_ReturnsExpectedErrorWithoutChanges(
        string scenario, HttpStatusCode expectedStatus, string expectedMessage)
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(IntegrationTestData.OrderNow));
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory,
            stock: scenario == "stock" ? 1 : 5, capacity: 1,
            published: scenario != "unpublished", bookings: scenario == "capacity" ? 1 : 0);
        IntegrationTestData.AuthenticateAs(factory, client, seed.StudentId);
        var valid = new PlaceOrderRequest(seed.MenuId, seed.Pickup,
            seed.Pickup.AddMinutes(15), [new(seed.EntryId, 2)]);
        var request = scenario switch
        {
            "menu" => valid with { DailyMenuId = Guid.NewGuid() },
            "window" => valid with { PickupStartsAt = seed.Pickup.AddHours(1) },
            "entry" => valid with { Lines = [new(Guid.NewGuid(), 2)] },
            "quantity" => valid with { Lines = [new(seed.EntryId, 0)] },
            "end" => valid with { PickupEndsAt = seed.Pickup.AddMinutes(30) },
            "empty" => valid with { Lines = [] },
            "nullLines" => valid with { Lines = null! },
            "nullLine" => valid with { Lines = [null!] },
            "duplicate" => valid with { Lines = [new(seed.EntryId, 1), new(seed.EntryId, 1)] },
            _ => valid
        };
        var before = await IntegrationTestData.ReadOrderStateAsync(factory);

        using var response = await client.PostAsJsonAsync("/api/orders", request);

        response.StatusCode.Should().Be(expectedStatus);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be(expectedMessage);
        (await IntegrationTestData.ReadOrderStateAsync(factory)).Should().BeEquivalentTo(before);
    }

    [Theory]
    [InlineData(8, 0)]
    [InlineData(8, 1)]
    public async Task Given_TimeAtOrAfterCutoff_When_PlacingOrder_Then_ReturnsConflictWithoutChanges(int hour, int minute)
    {
        using var factory = new SqliteWebApplicationFactory(new ManualTimeProvider(
            new DateTimeOffset(2026, 11, 3, hour, minute, 0, TimeSpan.Zero)));
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        IntegrationTestData.AuthenticateAs(factory, client, seed.StudentId);
        var request = new PlaceOrderRequest(seed.MenuId, seed.Pickup,
            seed.Pickup.AddMinutes(15), [new(seed.EntryId, 2)]);
        var before = await IntegrationTestData.ReadOrderStateAsync(factory);

        using var response = await client.PostAsJsonAsync("/api/orders", request);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.Content.ReadFromJsonAsync<string>()).Should().Be(
            "Orders can be placed only on the menu date before 10:00 campus time.");
        (await IntegrationTestData.ReadOrderStateAsync(factory)).Should().BeEquivalentTo(before);
    }
}
