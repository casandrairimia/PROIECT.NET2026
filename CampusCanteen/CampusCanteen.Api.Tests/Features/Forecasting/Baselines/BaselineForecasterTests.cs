using CampusCanteen.Api.Features.Forecasting.Baselines;
using Xunit;

namespace CampusCanteen.Api.Tests.Features.Forecasting.Baselines;

public sealed class BaselineForecasterTests
{
    [Fact]
    public void Predict_UsesPreviousWeekAndFourWeekAverage()
    {
        var history = new List<DailyDemandPoint>
        {
            new(new DateOnly(2026, 10, 26), 110),
            new(new DateOnly(2026, 11, 2), 125),
            new(new DateOnly(2026, 11, 9), 105),
            new(new DateOnly(2026, 11, 16), 120)
        };

        var dates = new[]
        {
            new DateOnly(2026, 11, 23)
        };

        var result = BaselineForecaster.Predict(
            history,
            dates);

        Assert.Single(result);
        Assert.Equal(120, result[0].SeasonalNaive);
        Assert.Equal(115, result[0].FourWeekAverage);
        Assert.Equal(4, result[0].FourWeekSamples);
    }

    [Fact]
    public void Predict_MissingLastWeek_ReturnsNullForNaive()
    {
        var history = new List<DailyDemandPoint>
        {
            new(new DateOnly(2026, 10, 26), 110),
            new(new DateOnly(2026, 11, 2), 125),
            new(new DateOnly(2026, 11, 9), 105)
        };

        var dates = new[]
        {
            new DateOnly(2026, 11, 23)
        };

        var result = BaselineForecaster.Predict(
            history,
            dates);

        Assert.Null(result[0].SeasonalNaive);

        Assert.Equal(
            (110 + 125 + 105) / 3.0,
            result[0].FourWeekAverage);
    }

    [Fact]
    public void Predict_DoesNotUseFutureObservations()
    {
        var history = new List<DailyDemandPoint>
        {
            new(new DateOnly(2026, 11, 24), 100)
        };

        var dates = new[]
        {
            new DateOnly(2026, 11, 23)
        };

        Assert.Throws<ArgumentException>(() =>
            BaselineForecaster.Predict(history, dates));
    }
}