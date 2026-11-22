
using CampusCanteen.Api.Features.Forecasting.Baselines;
using CampusCanteen.Api.Features.Forecasting.Evaluation;
using CampusCanteen.Api.Features.Forecasting.Ssa;
using Xunit;

namespace CampusCanteen.Api.Tests.Features.Forecasting.Evaluation;

public sealed class ForecastComparisonBacktesterTests
{
    private readonly ForecastComparisonBacktester _backtester =
        new(new SsaDemandForecaster());

    [Fact]
    public void Evaluate_ComparesAllThreeModels()
    {
        var history = GenerateHistory(weeks: 16);

        var result = _backtester.Evaluate(
            history,
            initialTrainingDays: 60,
            horizon: 5);

        Assert.Equal(80, result.HistoryDays);
        Assert.Equal(4, result.Folds);
        Assert.Equal(20, result.TestDays);
        Assert.Equal(20, result.CommonDays);

        Assert.Equal(3, result.Models.Count);

        Assert.Contains(result.Models,
            model => model.Model == "seasonalNaive");

        Assert.Contains(result.Models,
            model => model.Model == "fourWeekAverage");

        Assert.Contains(result.Models,
            model => model.Model == "ssa");

        var ssa = result.Models.Single(
            model => model.Model == "ssa");

        Assert.Equal(20, ssa.Predictions);
        Assert.Equal(100.0, ssa.CoveragePercent);

        Assert.NotNull(ssa.Mae);
        Assert.True(double.IsFinite(ssa.Mae.Value));

        Assert.InRange(
            result.SsaIntervalCoveragePercent,
            0.0,
            100.0);
    }

    [Fact]
    public void Evaluate_MatchesExistingBaselineBacktester()
    {
        var history = GenerateHistory(weeks: 16);

        var previous = BaselineBacktester.Evaluate(
            history,
            initialTrainingDays: 60,
            horizon: 5);

        var comparison = _backtester.Evaluate(
            history,
            initialTrainingDays: 60,
            horizon: 5);

        var naive = comparison.Models.Single(
            m => m.Model == "seasonalNaive");

        var average = comparison.Models.Single(
            m => m.Model == "fourWeekAverage");

        Assert.Equal(
            previous.SeasonalNaivePredictions,
            naive.Predictions);

        Assert.Equal(
            previous.FourWeekPredictions,
            average.Predictions);

        Assert.Equal(
            previous.CommonDays,
            comparison.CommonDays);

        Assert.Equal(
            previous.SeasonalNaiveMae!.Value,
            naive.Mae!.Value,
            precision: 6);

        Assert.Equal(
            previous.FourWeekAverageMae!.Value,
            average.Mae!.Value,
            precision: 6);
    }

    [Fact]
    public void Evaluate_ExcludesUnavailableBaselineDates()
    {
        // Create 17 calendar weeks, but omit week 12.
        //
        // After 60 training observations,
        // week 13 becomes the first test week.
        //
        // The previous-week baseline cannot predict
        // those five days because week 12 is missing.

        var history = GenerateHistory(
            weeks: 17,
            skippedWeek: 12);

        var result = _backtester.Evaluate(
            history,
            initialTrainingDays: 60,
            horizon: 5);

        var naive = result.Models.Single(
            m => m.Model == "seasonalNaive");

        var average = result.Models.Single(
            m => m.Model == "fourWeekAverage");

        var ssa = result.Models.Single(
            m => m.Model == "ssa");

        Assert.Equal(80, result.HistoryDays);
        Assert.Equal(20, result.TestDays);

        Assert.Equal(15, naive.Predictions);
        Assert.Equal(20, average.Predictions);
        Assert.Equal(20, ssa.Predictions);

        // All three predict the same 15 dates
        // used in the head-to-head comparison.

        Assert.Equal(15, result.CommonDays);
    }

    [Fact]
    public void Evaluate_RejectsInsufficientHistory()
    {
        var history = GenerateHistory(weeks: 12);

        Assert.Throws<ArgumentException>(() =>
            _backtester.Evaluate(
                history,
                initialTrainingDays: 60,
                horizon: 5));
    }

    private static DailyDemandPoint[] GenerateHistory(
        int weeks,
        int? skippedWeek = null)
    {
        var points = new List<DailyDemandPoint>();

        var firstMonday = new DateOnly(2026, 3, 2);

        for (int week = 0; week < weeks; week++)
        {
            if (week == skippedWeek)
                continue;

            for (int weekday = 0; weekday < 5; weekday++)
            {
                var date = firstMonday.AddDays(
                    week * 7 + weekday);

                // Deterministic demand with weekday
                // variation and gradual growth.

                double portions =
                    210 +
                    weekday * 15 +
                    week * 3 +
                    (week % 3);

                points.Add(new DailyDemandPoint(
                    date,
                    portions));
            }
        }

        return points.ToArray();
    }
}
