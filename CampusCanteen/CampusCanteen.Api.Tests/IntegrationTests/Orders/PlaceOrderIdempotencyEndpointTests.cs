using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.StudentProfiles;
using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Tests.Fakes;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Tests.IntegrationTests.Orders;

public sealed class PlaceOrderIdempotencyEndpointTests
{
    private const string Route = "/api/v1/orders";

    [Theory]
    [InlineData("/api/orders")]
    [InlineData("/api/v1/orders")]
    public async Task Given_SameKey_When_RetryingOrder_Then_ReturnsOriginalOrderWithoutReservingAgain(string route)
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        IntegrationTestData.AuthenticateAs(factory, client, seed.StudentId);
        var order = OrderFor(seed, quantity: 2);

        using var first = await SendAsync(client, order, "retry-key", route);
        using var retry = await SendAsync(client, order, "retry-key", route);

        first.StatusCode.Should().Be(HttpStatusCode.Created);
        retry.StatusCode.Should().Be(HttpStatusCode.Created);
        var firstBody = await first.Content.ReadFromJsonAsync<PlaceOrderResponse>();
        var retryBody = await retry.Content.ReadFromJsonAsync<PlaceOrderResponse>();
        retryBody!.OrderId.Should().Be(firstBody!.OrderId);
        retryBody.PickupCode.Should().Be(firstBody.PickupCode);
        retry.Headers.Location!.OriginalString.Should().Be($"{route}/{firstBody.OrderId}");
        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        (await db.Orders.AsNoTracking().SingleAsync()).Id.Should().Be(firstBody.OrderId);
        (await db.DailyMenus.AsNoTracking().Include(m => m.Entries).SingleAsync())
            .Entries.Should().ContainSingle().Which.AvailableStock.Should().Be(3);
        (await db.PickupWindows.AsNoTracking().SingleAsync()).BookedCount.Should().Be(1);
        (await db.OrderIdempotencyKeys.AsNoTracking().SingleAsync()).Should().BeEquivalentTo(new
        {
            seed.StudentId, Key = "retry-key", OrderId = firstBody.OrderId
        });
    }

    [Fact]
    public async Task Given_ConcurrentRequestsWithSameKey_When_PlacingOrder_Then_CreatesOneOrderAndReturnsItToAll()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        IntegrationTestData.AuthenticateAs(factory, client, seed.StudentId);
        var order = OrderFor(seed, quantity: 1);

        var responses = await Task.WhenAll(Enumerable.Range(0, 5)
            .Select(_ => SendAsync(client, order, "concurrent-key")));

        responses.Select(response => response.StatusCode).Should().AllBeEquivalentTo(HttpStatusCode.Created);
        var bodies = await Task.WhenAll(responses.Select(response =>
            response.Content.ReadFromJsonAsync<PlaceOrderResponse>()));
        var orderId = bodies.Select(body => body!.OrderId).Distinct().Should().ContainSingle().Subject;
        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        (await db.Orders.AsNoTracking().SingleAsync()).Id.Should().Be(orderId);
        (await db.DailyMenus.AsNoTracking().Include(m => m.Entries).SingleAsync())
            .Entries.Should().ContainSingle().Which.AvailableStock.Should().Be(4);
        (await db.PickupWindows.AsNoTracking().SingleAsync()).BookedCount.Should().Be(1);
        (await db.OrderIdempotencyKeys.AsNoTracking().CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Given_SameKeyWithDifferentOrder_When_PlacingOrder_Then_ReturnsConflictWithoutChanges()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        IntegrationTestData.AuthenticateAs(factory, client, seed.StudentId);
        using var original = await SendAsync(client, OrderFor(seed, quantity: 1), "reused-key");
        var before = await IntegrationTestData.ReadOrderStateAsync(factory);

        using var response = await SendAsync(client, OrderFor(seed, quantity: 2), "reused-key");

        original.StatusCode.Should().Be(HttpStatusCode.Created);
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.Content.ReadFromJsonAsync<string>())
            .Should().Be("Cheia a fost folosită pentru o altă comandă.");
        (await IntegrationTestData.ReadOrderStateAsync(factory)).Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task Given_TwoStudentsWithSameKey_When_PlacingOrders_Then_CreatesSeparateOrders()
    {
        using var factory = CreateFactory();
        using var firstClient = factory.CreateClient();
        using var secondClient = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        var secondStudentId = Guid.NewGuid();
        IntegrationTestData.AuthenticateAs(factory, firstClient, seed.StudentId);
        IntegrationTestData.AuthenticateAs(factory, secondClient, secondStudentId);
        var order = OrderFor(seed, quantity: 1);

        using var first = await SendAsync(firstClient, order, "shared-key");
        using var second = await SendAsync(secondClient, order, "shared-key");

        first.StatusCode.Should().Be(HttpStatusCode.Created);
        second.StatusCode.Should().Be(HttpStatusCode.Created);
        var firstBody = await first.Content.ReadFromJsonAsync<PlaceOrderResponse>();
        var secondBody = await second.Content.ReadFromJsonAsync<PlaceOrderResponse>();
        secondBody!.OrderId.Should().NotBe(firstBody!.OrderId);
        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        (await db.Orders.AsNoTracking().Select(o => o.StudentId).ToListAsync())
            .Should().BeEquivalentTo([seed.StudentId, secondStudentId]);
        (await db.DailyMenus.AsNoTracking().Include(m => m.Entries).SingleAsync())
            .Entries.Should().ContainSingle().Which.AvailableStock.Should().Be(3);
    }

    [Fact]
    public async Task Given_TooLongKey_When_PlacingOrder_Then_ReturnsBadRequestWithoutChanges()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        IntegrationTestData.AuthenticateAs(factory, client, seed.StudentId);
        var before = await IntegrationTestData.ReadOrderStateAsync(factory);

        using var response = await SendAsync(client, OrderFor(seed, quantity: 1), new string('k', 101));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<string>())
            .Should().Be("Cheia de idempotency trebuie sa aiba 1-100 caractere.");
        (await IntegrationTestData.ReadOrderStateAsync(factory)).Should().BeEquivalentTo(before);
        (await factory.CreateScopedService<CampusCanteenDbContext>().OrderIdempotencyKeys.CountAsync())
            .Should().Be(0);
    }

    [Fact]
    public async Task Given_AllergenWarningThenConfirmation_When_RetryingWithSameKey_Then_CreatesOneOrder()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        var account = new StudentAccount("idempotency@student.uaic.ro", "unused-test-hash");
        var profile = StudentProfile.Create(account.Id,
            new StudentProfileData("Ana Popescu", null, false, false, false, true, ["celery"])).Value;
        var seedDb = factory.CreateScopedService<CampusCanteenDbContext>();
        seedDb.StudentAccounts.Add(account);
        seedDb.StudentProfiles.Add(profile);
        await seedDb.SaveChangesAsync();
        IntegrationTestData.AuthenticateAs(factory, client, account.Id);
        var order = OrderFor(seed, quantity: 1);
        using var warning = await SendAsync(client, order, "allergen-key");
        var confirmation = (await warning.Content.ReadFromJsonAsync<AllergenWarning>())!.Confirmation;

        using var confirmed = await SendAsync(client, order with { AllergenConfirmation = confirmation }, "allergen-key");
        using var retry = await SendAsync(client, order with { AllergenConfirmation = confirmation }, "allergen-key");

        warning.StatusCode.Should().Be(HttpStatusCode.Conflict);
        confirmed.StatusCode.Should().Be(HttpStatusCode.Created);
        retry.StatusCode.Should().Be(HttpStatusCode.Created);
        var confirmedBody = await confirmed.Content.ReadFromJsonAsync<PlaceOrderResponse>();
        (await retry.Content.ReadFromJsonAsync<PlaceOrderResponse>())!.OrderId.Should().Be(confirmedBody!.OrderId);
        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        (await db.Orders.AsNoTracking().SingleAsync()).StudentId.Should().Be(account.Id);
        (await db.DailyMenus.AsNoTracking().Include(m => m.Entries).SingleAsync())
            .Entries.Should().ContainSingle().Which.AvailableStock.Should().Be(4);
    }

    private static SqliteWebApplicationFactory CreateFactory() =>
        new(new ManualTimeProvider(IntegrationTestData.OrderNow));

    private static PlaceOrderRequest OrderFor(IntegrationTestData.OrderSeed seed, int quantity) =>
        new(seed.MenuId, seed.Pickup, seed.Pickup.AddMinutes(15), [new(seed.EntryId, quantity)]);

    private static Task<HttpResponseMessage> SendAsync(
        HttpClient client, PlaceOrderRequest order, string key, string route = Route)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, route) { Content = JsonContent.Create(order) };
        request.Headers.Add("Idempotency-Key", key);
        return client.SendAsync(request);
    }
}
