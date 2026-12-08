using System.Net.Http.Json;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Features.KitchenStock;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Tests.IntegrationTests.KitchenStock;

public class GetLowStockEndpointTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Given_NonPositiveThreshold_When_StartingApi_Then_RejectsConfiguration(int threshold)
    {
        using var sqlite = new SqliteWebApplicationFactory();
        using var factory = sqlite.WithWebHostBuilder(builder =>
            builder.UseSetting("Kitchen:LowStockThreshold", threshold.ToString()));

        var act = () => factory.CreateClient();

        act.Should().Throw<OptionsValidationException>()
            .WithMessage("*Kitchen:LowStockThreshold must be positive*");
    }

    [Theory]
    [InlineData(9, false)]
    [InlineData(8, false)]
    [InlineData(7, true)]
    [InlineData(0, true)]
    public async Task Staff_see_only_dishes_below_the_configured_threshold_for_the_requested_date(
        int remaining, bool shouldAppear)
    {
        using var sqlite = new SqliteWebApplicationFactory();
        using var factory = sqlite.WithWebHostBuilder(builder => builder.UseSetting("Kitchen:LowStockThreshold", "8"));
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusCanteenDbContext>();
        var dish = MenuItem.Create("Soup", "Vegetable soup", 10m, ["Carrot"], []).Value;
        var date = new DateOnly(2026, 12, 7);
        var menu = DailyMenu.Create(date, new TimeOnly(11, 0)).Value;
        var entry = DailyMenuEntry.Create(dish.Id, 10).Value;
        menu.AddEntry(entry);
        menu.Publish();
        menu.ReservePortions(entry.Id, 10 - remaining).IsSuccess.Should().BeTrue();
        var tomorrow = DailyMenu.Create(date.AddDays(1), new TimeOnly(11, 0)).Value;
        tomorrow.AddEntry(DailyMenuEntry.Create(dish.Id, 0).Value);
        tomorrow.Publish();
        db.MenuItems.Add(dish);
        db.DailyMenus.AddRange(menu, tomorrow);
        await db.SaveChangesAsync();

        var response = await client.GetFromJsonAsync<LowStockResponse>("/api/v1/kitchen/stock/low?date=2026-12-07");

        response!.Threshold.Should().Be(8);
        if (shouldAppear)
            response.Items.Should().Equal(new LowStockItem(entry.Id, dish.Name, remaining));
        else
            response.Items.Should().BeEmpty();
    }
}
