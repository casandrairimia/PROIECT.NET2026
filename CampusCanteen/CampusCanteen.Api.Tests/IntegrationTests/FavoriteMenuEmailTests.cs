using System.Net.Http.Json;
using CampusCanteen.Api.Tests.Fakes;
using CampusCanteen.Api.Features.Favorites;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Tests.IntegrationTests;

public sealed class FavoriteMenuEmailTests
{
    [Fact]
    public async Task PublishedFavorites_AreGroupedOncePerStudentAndDay_BeforeCutoff()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        const string email = "favorites@student.uaic.ro";
        await IntegrationTestData.SignInStudentAsync(factory, client, email);
        var soup = await IntegrationTestData.SeedMenuItemAsync(factory, "Soup");
        var pasta = await IntegrationTestData.SeedMenuItemAsync(factory, "Pasta");
        var cake = await IntegrationTestData.SeedMenuItemAsync(factory, "Cake");
        foreach (var item in new[] { soup, pasta, cake })
            (await client.PutAsync($"/api/v1/student/favorites/{item.Id}", null)).EnsureSuccessStatusCode();

        var morning = new DateTimeOffset(2099, 1, 15, 5, 0, 0, TimeSpan.Zero);
        var date = DateOnly.FromDateTime(morning.Date);
        await IntegrationTestData.SeedDailyMenuAsync(factory, date, (soup.Id, 1), (pasta.Id, 2), (cake.Id, 0));
        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        async Task Check(DateTimeOffset now) =>
            await factory.CreateScopedService<FavoriteMenuEmails>().QueueAsync(now, CancellationToken.None);

        await Check(morning);
        var menu = await db.DailyMenus.Include(m => m.Entries).SingleAsync();
        menu.Publish().IsSuccess.Should().BeTrue();
        await db.SaveChangesAsync();
        await Check(morning.AddDays(-1));
        await Check(morning.AddMinutes(-1));
        await Check(morning.AddHours(3));
        (await db.EmailDeliveries.CountAsync()).Should().Be(0);

        await Check(morning);
        var delivery = await db.EmailDeliveries.SingleAsync();
        delivery.To.Should().Be(email);
        delivery.Body.Should().Contain("Soup").And.Contain("Pasta").And.NotContain("Cake");
        delivery.ExpiresAt.Should().Be(morning.AddHours(3).ToUnixTimeSeconds());
        await db.EmailDeliveries.ExecuteDeleteAsync();
        await Check(morning.AddMinutes(1));
        (await db.EmailDeliveries.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Dispatcher_SendsOnlyToStudentsWithNotificationsEnabled()
    {
        var clock = new ManualTimeProvider(DateTimeOffset.UtcNow);
        using var factory = new SqliteWebApplicationFactory(clock);
        using var first = factory.CreateClient();
        using var second = factory.CreateClient();
        const string recipient = "enabled@student.uaic.ro";
        await IntegrationTestData.SignInStudentAsync(factory, first, recipient);
        await IntegrationTestData.SignInStudentAsync(factory, second, "disabled@student.uaic.ro");
        (await second.PostAsJsonAsync("/api/v1/student/profile",
            new { fullName = "Ana Popescu", orderNotifications = false })).EnsureSuccessStatusCode();

        var dish = await IntegrationTestData.SeedMenuItemAsync(factory, "Pasta");
        var path = $"/api/v1/student/favorites/{dish.Id}";
        (await first.PutAsync(path, null)).EnsureSuccessStatusCode();
        (await second.PutAsync(path, null)).EnsureSuccessStatusCode();

        var morning = new DateTimeOffset(2099, 6, 15, 4, 0, 0, TimeSpan.Zero);
        await IntegrationTestData.SeedDailyMenuAsync(factory, DateOnly.FromDateTime(morning.Date), (dish.Id, 5));
        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        var menu = await db.DailyMenus.Include(m => m.Entries).SingleAsync();
        menu.Publish().IsSuccess.Should().BeTrue();
        await db.SaveChangesAsync();

        clock.SetUtcNow(morning);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        await factory.CreateScopedService<FavoriteMenuEmails>().QueueAsync(morning, timeout.Token);
        (await db.FavoriteMenuAlerts.CountAsync()).Should().Be(1);
        SentEmail message;
        do
        {
            message = await factory.Emails.ReadNextAsync(timeout.Token);
        } while (!message.Subject.Contains("Favoritele tale"));

        message.To.Should().Be(recipient);
        message.Body.Should().Contain("Pasta");
    }
}
