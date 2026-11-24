
using CampusCanteen.Api.Features.Forecasting.Baselines;
using CampusCanteen.Api.Features.Forecasting.Evaluation;
using Xunit;

namespace CampusCanteen.Api.Tests.Features.Forecasting.Evaluation;

public sealed class BaselineBacktesterTests
{
    [Fact]
    public void StableWeeklyPattern_ProducesZeroMae()
    {
        var history = GenerateWeeklyHistory(
            weeks: 10,
            weeklyGrowth: 0);

        var result = BaselineBacktester.Evaluate(
            history,
            initialTrainingDays: 25,
            horizon: 5);

        Assert.Equal(5, result.Folds);
        Assert.Equal(25, result.TestDays);
        Assert.Equal(25, result.CommonDays);

        Assert.Equal(0.0, result.SeasonalNaiveMae);
        Assert.Equal(0.0, result.FourWeekAverageMae);
    }

    [Fact]
    public void GrowingDemand_ProducesNonZeroErrors()
    {
        var history = GenerateWeeklyHistory(
            weeks: 10,
            weeklyGrowth: 10);

        var result = BaselineBacktester.Evaluate(
            history,
            initialTrainingDays: 25,
            horizon: 5);

        // Demand grows by 10 portions each week.
        // Copying last week's values is not exact.

        Assert.NotNull(result.SeasonalNaiveMae);
        Assert.True(result.SeasonalNaiveMae > 0);

        Assert.NotNull(result.FourWeekAverageMae);
        Assert.True(result.FourWeekAverageMae > 0);
    }

    [Fact]
    public void InsufficientHistory_ThrowsException()
    {
        var history = GenerateWeeklyHistory(
            weeks: 4,
            weeklyGrowth: 0);

        Assert.Throws<ArgumentException>(() =>
            BaselineBacktester.Evaluate(
                history,
                initialTrainingDays: 20,
                horizon: 5));
    }

    private static DailyDemandPoint[] GenerateWeeklyHistory(
        int weeks,
        double weeklyGrowth)
    {
        var result = new List<DailyDemandPoint>();

        var firstMonday = new DateOnly(2026, 9, 7);

        for (int week = 0; week < weeks; week++)
        {
            for (int weekday = 0; weekday < 5; weekday++)
            {
                var date = firstMonday
                    .AddDays(week * 7 + weekday);

                double portions =
                    100 + weekday * 10 + week * weeklyGrowth;

                result.Add(new DailyDemandPoint(
                    date,
                    portions));
            }
        }

        return result.ToArray();
    }
}
