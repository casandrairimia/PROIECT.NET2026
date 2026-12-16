using System.Net.Http.Headers;
using System.Net.Http.Json;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Features.Auth.Login;
using CampusCanteen.Api.Features.Auth.Register;
using CampusCanteen.Api.Features.Auth.VerifyEmail;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Domain.Reviews;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Infrastructure.Persistence.Configurations;
using CampusCanteen.Api.Infrastructure.Auth;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace CampusCanteen.Api.Tests.IntegrationTests;

internal sealed record ValidationProblemBody(int Status, Dictionary<string, string[]> Errors);

internal static class IntegrationTestData
{
    public static async Task AssertProblemDetailsOrEmptyAsync(HttpResponseMessage response)
    {
        if ((int)response.StatusCode >= 400)
        {
            response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
            var body = await response.Content.ReadAsStringAsync();
            body.Should().Contain($"\"status\":{(int)response.StatusCode}");
            return;
        }

        (await response.Content.ReadAsStringAsync()).Should().BeEmpty();
    }

    public static readonly DateTimeOffset OrderNow = new(2026, 11, 3, 7, 0, 0, TimeSpan.Zero);
    public sealed record OrderSeed(Guid StudentId, Guid MenuId, Guid EntryId, DateTimeOffset Pickup);

    // Signed with the API's key but the system clock: JWT lifetime is checked against real time,
    // while order tests freeze the API clock on a past date.
    public static void AuthenticateAs(SqliteWebApplicationFactory factory, HttpClient client, Guid studentId) =>
        AuthenticateAs(factory, client, studentId, UserRole.Student);

    // Staff routes only check the role, so a fresh account id is enough.
    public static void AuthenticateAs(WebApplicationFactory<Program> factory, HttpClient client, UserRole role) =>
        AuthenticateAs(factory, client, Guid.NewGuid(), role);

    private static void AuthenticateAs(
        WebApplicationFactory<Program> factory, HttpClient client, Guid accountId, UserRole role)
    {
        var security = new StudentLoginSecurity(new PasswordHasher<string>(), TimeProvider.System,
            factory.Services.GetRequiredService<SigningCredentials>());
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", security.IssueAccessToken(accountId, role));
    }

    public const string TestPassword = "Test-only-password-123!";

    // Full real flow: register, verify-email, login. The code comes from the factory's fixed generator.
    public static async Task<Guid> SignInStudentAsync(
        SqliteWebApplicationFactory factory, HttpClient client, string email)
    {
        var credentials = new { email, password = TestPassword };
        using var registered = await client.PostAsJsonAsync("/api/v1/auth/register", credentials);
        var account = (await registered.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<RegisterResponse>())!;
        using var verified = await client.PostAsJsonAsync("/api/v1/auth/verify-email",
            new VerifyEmailRequest(account.VerificationChallengeId, SqliteWebApplicationFactory.OtpCode));
        verified.EnsureSuccessStatusCode();

        using var loggedIn = await client.PostAsJsonAsync("/api/v1/auth/login", credentials);
        var token = (await loggedIn.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<LoginResponse>())!;

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
        return account.StudentId;
    }

    public static async Task<StudentAccount> SeedAccountAsync(
        SqliteWebApplicationFactory factory, bool verified = true, UserRole role = UserRole.Student,
        string email = "ana@student.uaic.ro")
    {
        var hasher = new PasswordHasher<string>();
        var account = new StudentAccount(email, hasher.HashPassword(email, TestPassword), role);
        if (verified)
            account.MarkEmailVerified(factory.Services.GetRequiredService<TimeProvider>().GetUtcNow());

        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        db.StudentAccounts.Add(account);
        await db.SaveChangesAsync();
        return account;
    }

    // The stored hash matches SqliteWebApplicationFactory.OtpCode; the challenge starts at the API's current time.
    public static async Task<OtpChallenge> SeedChallengeAsync(
        SqliteWebApplicationFactory factory, StudentAccount account, OtpPurpose purpose)
    {
        var codeHash = factory.CreateScopedService<IStudentLoginSecurity>().HashOtp(SqliteWebApplicationFactory.OtpCode);
        var now = factory.Services.GetRequiredService<TimeProvider>().GetUtcNow();
        var challenge = OtpChallenge.Create(account.Id, purpose, codeHash, now);

        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        db.OtpChallenges.Add(challenge);
        await db.SaveChangesAsync();
        return challenge;
    }

    // SQLite cannot order by DateTimeOffset, so the oldest-first order is applied after reading.
    public static async Task<List<OtpChallenge>> ReadChallengesAsync(SqliteWebApplicationFactory factory) =>
        (await factory.CreateScopedService<CampusCanteenDbContext>().OtpChallenges
            .AsNoTracking()
            .ToListAsync())
        .OrderBy(challenge => challenge.CreatedAt)
        .ToList();

    public static Task<List<StudentAccount>> ReadAccountsAsync(SqliteWebApplicationFactory factory) =>
        factory.CreateScopedService<CampusCanteenDbContext>().StudentAccounts
            .AsNoTracking()
            .ToListAsync();

    public static async Task<OrderSeed> SeedOrderingDataAsync(
        SqliteWebApplicationFactory factory, int stock = 5, int capacity = 5,
        bool published = true, int bookings = 0, int minute = 0, Guid? studentId = null)
    {
        var item = await SeedMenuItemAsync(factory);
        var menu = await SeedDailyMenuAsync(factory, new DateOnly(2026, 11, 3), (item.Id, stock));
        if (published)
        {
            var db = factory.CreateScopedService<CampusCanteenDbContext>();
            var tracked = await db.DailyMenus.Include(m => m.Entries).SingleAsync(m => m.Id == menu.Id);
            tracked.Publish();
            await db.SaveChangesAsync();
        }
        var pickup = OrderNow.AddHours(3).AddMinutes(minute);
        await SeedPickupWindowAsync(factory, pickup, capacity, bookings);
        return new(studentId ?? Guid.NewGuid(), menu.Id, menu.Entries.Single().Id, pickup);
    }

    public static async Task<Order> SeedOrderAsync(SqliteWebApplicationFactory factory,
        OrderSeed seed, DateTimeOffset? placedAt = null, OrderStatus status = OrderStatus.Placed)
    {
        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        var menu = await db.DailyMenus.Include(m => m.Entries).SingleAsync(m => m.Id == seed.MenuId);
        var window = await db.PickupWindows.SingleAsync(w => w.StartsAt == seed.Pickup);
        var clock = new Fakes.ManualTimeProvider(placedAt ?? OrderNow);
        var order = Order.Create(seed.StudentId, menu.Id, menu.Date, window,
            [OrderLine.Create(seed.EntryId, 2, 12.50m).Value], clock,
            TimeZoneInfo.FindSystemTimeZoneById("Europe/Bucharest")).Value;
        menu.ReservePortions(seed.EntryId, 2);
        window.Reserve();
        if (status == OrderStatus.Cancelled)
        {
            order.Cancel(clock);
            menu.ReleasePortions(seed.EntryId, 2);
            window.Release();
        }
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        return order;
    }

    // Stores the status directly, so every status is reachable regardless of the clock.
    public static async Task<(Guid StudentId, Guid MenuItemId)> SeedOrderedDishAsync(
        SqliteWebApplicationFactory factory, OrderStatus status)
    {
        var seed = await SeedOrderingDataAsync(factory);
        var order = await SeedOrderAsync(factory, seed);
        await factory.CreateScopedService<CampusCanteenDbContext>().Orders
            .Where(stored => stored.Id == order.Id)
            .ExecuteUpdateAsync(update => update.SetProperty(stored => stored.Status, status));
        return (seed.StudentId, (await ReadMenuItemsAsync(factory)).Single().Id);
    }

    public static async Task<MenuItemReview> SeedReviewAsync(SqliteWebApplicationFactory factory,
        Guid studentId, Guid menuItemId, int rating, string? comment, DateTimeOffset createdAt)
    {
        var review = MenuItemReview.Create(studentId, menuItemId, rating, comment, createdAt).Value;
        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        db.MenuItemReviews.Add(review);
        await db.SaveChangesAsync();
        return review;
    }

    public static Task<List<MenuItemReview>> ReadReviewsAsync(SqliteWebApplicationFactory factory) =>
        factory.CreateScopedService<CampusCanteenDbContext>().MenuItemReviews
            .AsNoTracking()
            .ToListAsync();

    public static async Task<object> ReadOrderStateAsync(SqliteWebApplicationFactory factory)
    {
        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        return new
        {
            Orders = await db.Orders.AsNoTracking().Include(o => o.Lines).Include(o => o.PickupWindow).ToListAsync(),
            Menus = await db.DailyMenus.AsNoTracking().Include(m => m.Entries).ToListAsync(),
            Windows = await db.PickupWindows.AsNoTracking().ToListAsync()
        };
    }

    public static readonly TimeOnly Cutoff = new(10, 0);

    public static async Task<MenuItem> SeedMenuItemAsync(
        SqliteWebApplicationFactory factory, string title = "Soup", decimal price = 12.50m)
    {
        var item = MenuItem.Create(title, "Vegetable soup", price, ["Carrot", "Potato"], ["Celery"]).Value;
        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        db.MenuItems.Add(item);
        await db.SaveChangesAsync();
        return item;
    }

    public static async Task<DailyMenu> SeedDailyMenuAsync(
        SqliteWebApplicationFactory factory, DateOnly date, params (Guid MenuItemId, int Stock)[] entries)
    {
        var menu = DailyMenu.Create(date, Cutoff).Value;
        foreach (var (menuItemId, stock) in entries)
            menu.AddEntry(DailyMenuEntry.Create(menuItemId, stock).Value);

        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        db.DailyMenus.Add(menu);
        await db.SaveChangesAsync();
        return menu;
    }

    public static Task<List<MenuItem>> ReadMenuItemsAsync(SqliteWebApplicationFactory factory) =>
        factory.CreateScopedService<CampusCanteenDbContext>().MenuItems
            .AsNoTracking()
            .ToListAsync();

    public static Task<List<DailyMenu>> ReadDailyMenusAsync(SqliteWebApplicationFactory factory) =>
        factory.CreateScopedService<CampusCanteenDbContext>().DailyMenus
            .AsNoTracking()
            .Include(menu => menu.Entries)
            .ToListAsync();

    public static Task<int> CountDailyMenuEntriesAsync(SqliteWebApplicationFactory factory) =>
        factory.CreateScopedService<CampusCanteenDbContext>().Set<DailyMenuEntry>().CountAsync();

    public static async Task<PickupWindow> SeedPickupWindowAsync(
        SqliteWebApplicationFactory factory, DateTimeOffset startsAt, int capacity, int bookings = 0)
    {
        var window = PickupWindow.Create(startsAt, startsAt.AddMinutes(15), capacity).Value;
        for (var i = 0; i < bookings; i++)
            window.Reserve();

        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        db.PickupWindows.Add(window);
        // The UTC shadow column is normally filled by EfPickupWindowRepository.AddAsync.
        db.Entry(window).Property(PickupWindowConfiguration.StartsAtUtcTicks).CurrentValue = startsAt.UtcTicks;
        await db.SaveChangesAsync();
        return window;
    }

    public static Task<List<PickupWindow>> ReadPickupWindowsAsync(SqliteWebApplicationFactory factory) =>
        factory.CreateScopedService<CampusCanteenDbContext>().PickupWindows
            .AsNoTracking()
            .ToListAsync();
}
