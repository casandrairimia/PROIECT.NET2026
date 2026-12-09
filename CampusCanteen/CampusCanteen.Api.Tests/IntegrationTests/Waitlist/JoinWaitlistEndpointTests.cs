using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Features.Waitlist.JoinWaitlist;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace CampusCanteen.Api.Tests.IntegrationTests.Waitlist;

public sealed class JoinWaitlistEndpointTests
{
    [Fact]
    public async Task Student_can_join_waitlist_when_stock_is_zero()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.Student);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusCanteenDbContext>();

        var dish = MenuItem.Create("Soup", "Vegetable soup", 10m, ["Carrot"], []).Value;
        var date = new DateOnly(2026, 12, 7);
        var menu = DailyMenu.Create(date, new TimeOnly(11, 0)).Value;
        var entry = DailyMenuEntry.Create(dish.Id, 0).Value;
        menu.AddEntry(entry);
        menu.Publish();

        db.MenuItems.Add(dish);
        db.DailyMenus.Add(menu);
        await db.SaveChangesAsync();

        var command = new JoinWaitlistCommand(entry.Id);
        var response = await client.PostAsJsonAsync("/api/v1/waitlist", command);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var waitlist = await db.StockWaitlist.FindAsync(entry.Id);
        db.StockWaitlist.Should().ContainSingle();
    }

    [Fact]
    public async Task Student_cannot_join_waitlist_when_stock_is_available()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.Student);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusCanteenDbContext>();

        var dish = MenuItem.Create("Soup", "Vegetable soup", 10m, ["Carrot"], []).Value;
        var date = new DateOnly(2026, 12, 7);
        var menu = DailyMenu.Create(date, new TimeOnly(11, 0)).Value;
        var entry = DailyMenuEntry.Create(dish.Id, 10).Value;
        menu.AddEntry(entry);
        menu.Publish();

        db.MenuItems.Add(dish);
        db.DailyMenus.Add(menu);
        await db.SaveChangesAsync();

        var command = new JoinWaitlistCommand(entry.Id);
        var response = await client.PostAsJsonAsync("/api/v1/waitlist", command);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        db.StockWaitlist.Should().BeEmpty();
    }

    [Fact]
    public async Task Student_cannot_join_waitlist_twice_for_same_entry()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.Student);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusCanteenDbContext>();

        var dish = MenuItem.Create("Soup", "Vegetable soup", 10m, ["Carrot"], []).Value;
        var date = new DateOnly(2026, 12, 7);
        var menu = DailyMenu.Create(date, new TimeOnly(11, 0)).Value;
        var entry = DailyMenuEntry.Create(dish.Id, 0).Value;
        menu.AddEntry(entry);
        menu.Publish();

        db.MenuItems.Add(dish);
        db.DailyMenus.Add(menu);
        await db.SaveChangesAsync();

        var command = new JoinWaitlistCommand(entry.Id);
        await client.PostAsJsonAsync("/api/v1/waitlist", command);
        var secondResponse = await client.PostAsJsonAsync("/api/v1/waitlist", command);

        secondResponse.StatusCode.Should().Be(HttpStatusCode.Conflict);
        db.StockWaitlist.Should().ContainSingle();
    }
}
