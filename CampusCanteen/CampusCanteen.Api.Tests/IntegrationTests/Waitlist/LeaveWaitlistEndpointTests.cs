using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Features.Waitlist.JoinWaitlist;
using CampusCanteen.Api.Features.Waitlist.LeaveWaitlist;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace CampusCanteen.Api.Tests.IntegrationTests.Waitlist;

public sealed class LeaveWaitlistEndpointTests
{
    [Fact]
    public async Task Student_can_leave_waitlist_when_enrolled()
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

        // Join first
        await client.PostAsJsonAsync("/api/v1/waitlist", new JoinWaitlistCommand(entry.Id));

        // Then leave
        var command = new LeaveWaitlistCommand(entry.Id);
        var request = new HttpRequestMessage(HttpMethod.Delete, "/api/v1/waitlist")
        {
            Content = JsonContent.Create(command)
        };
        var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        db.StockWaitlist.Should().BeEmpty();
    }

    [Fact]
    public async Task Student_cannot_leave_waitlist_when_not_enrolled()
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

        var command = new LeaveWaitlistCommand(entry.Id);
        var request = new HttpRequestMessage(HttpMethod.Delete, "/api/v1/waitlist")
        {
            Content = JsonContent.Create(command)
        };
        var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
