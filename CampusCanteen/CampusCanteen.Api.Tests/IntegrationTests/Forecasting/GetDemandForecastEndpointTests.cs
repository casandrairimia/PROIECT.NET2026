using System.Net.Http.Json;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Features.Forecasting.GetDemandForecast;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Tests.Fakes;
using CampusCanteen.Api.Tests.Infrastructure;

namespace CampusCanteen.Api.Tests.IntegrationTests.Forecasting;

public sealed class GetDemandForecastEndpointTests
{
    [Fact]
    public async Task KitchenStaffCanForecastFiveDaysFromStoredSyntheticDemand()
    {
        var clock = new ManualTimeProvider(new DateTimeOffset(2026, 11, 23, 8, 0, 0, TimeSpan.Zero));
        using var factory = new SqliteWebApplicationFactory(clock);
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);

        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        var itemId = Guid.NewGuid();
        var firstDay = new DateOnly(2026, 8, 3);
        var history = Enumerable.Range(0, 84)
            .Select(offset => firstDay.AddDays(offset))
            .Where(date => date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
            .Select(date => new SyntheticDemandObservation("realistic", date, itemId, "Soup",
                20 + (int)date.DayOfWeek, 123));
        db.SyntheticDemandObservations.AddRange(history);
        await db.SaveChangesAsync();

        var forecast = await client.GetFromJsonAsync<GetDemandForecastResponse>(
            "/api/v1/menu/forecast?source=synthetic&scenario=realistic&model=ssa&days=5");

        Assert.NotNull(forecast);
        Assert.Equal("ssa", forecast.SelectedModel);
        Assert.Equal(5, forecast.SelectedPredictions.Count);
        Assert.Equal(forecast.SsaPredictions.ToArray(), forecast.SelectedPredictions.ToArray());
        Assert.All(forecast.SelectedPredictions, day =>
        {
            Assert.True(double.IsFinite(day.PredictedPortions));
            Assert.InRange(day.PredictedPortions, day.LowerBound!.Value, day.UpperBound!.Value);
        });
    }

    [Fact]
    public async Task ForecastCanBeLimitedToOneMenuItemOrIncludeAllItems()
    {
        var clock = new ManualTimeProvider(new DateTimeOffset(2026, 11, 23, 8, 0, 0, TimeSpan.Zero));
        using var factory = new SqliteWebApplicationFactory(clock);
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);

        var db = factory.CreateScopedService<CampusCanteenDbContext>();
        var soupId = Guid.NewGuid();
        var pastaId = Guid.NewGuid();
        var firstDay = new DateOnly(2026, 6, 1);
        var history = Enumerable.Range(0, 175)
            .Select(offset => firstDay.AddDays(offset))
            .Where(date => date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
            .SelectMany(date => new[]
            {
                new SyntheticDemandObservation("realistic", date, soupId, "Soup", 20, 123),
                new SyntheticDemandObservation("realistic", date, pastaId, "Pasta", 5, 123)
            });
        db.SyntheticDemandObservations.AddRange(history);
        await db.SaveChangesAsync();

        var total = await client.GetFromJsonAsync<GetDemandForecastResponse>(
            "/api/v1/menu/forecast?source=synthetic&scenario=realistic&model=fourWeekAverage");
        var soup = await client.GetFromJsonAsync<GetDemandForecastResponse>(
            $"/api/v1/menu/forecast?source=synthetic&scenario=realistic&model=fourWeekAverage&menuItemId={soupId}");

        Assert.NotNull(total);
        Assert.NotNull(soup);
        Assert.All(total.SelectedPredictions, day => Assert.Equal(25, day.PredictedPortions));
        Assert.All(soup.SelectedPredictions, day => Assert.Equal(20, day.PredictedPortions));
    }

    [Fact]
    public async Task ForecastRejectsEmptyMenuItemId()
    {
        var clock = new ManualTimeProvider(new DateTimeOffset(2026, 11, 23, 8, 0, 0, TimeSpan.Zero));
        using var factory = new SqliteWebApplicationFactory(clock);
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);

        var response = await client.GetAsync(
            "/api/v1/menu/forecast?menuItemId=00000000-0000-0000-0000-000000000000");

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ForecastRejectsMalformedMenuItemId()
    {
        var clock = new ManualTimeProvider(new DateTimeOffset(2026, 11, 23, 8, 0, 0, TimeSpan.Zero));
        using var factory = new SqliteWebApplicationFactory(clock);
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);

        var response = await client.GetAsync("/api/v1/menu/forecast?menuItemId=not-a-guid");

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
    }
}
