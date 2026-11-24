
using CampusCanteen.Api.Features.Forecasting.Evaluation;
using CampusCanteen.Api.Features.Forecasting.GetDemandForecast;
using Xunit;

namespace CampusCanteen.Api.Tests.Features.Forecasting.GetDemandForecast;

public sealed class ForecastMethodSelectorTests
{
    [Fact]
    public void Select_ChoosesLowestCommonDaysMae()
    {
        var comparison = CreateComparison(commonDays: 15);

        var available = new[]
        {
            "seasonalNaive",
            "fourWeekAverage",
            "ssa"
        };

        var selected = ForecastMethodSelector.Select(
            available,
            comparison);

        Assert.Equal("ssa", selected);
    }

    [Fact]
    public void Select_ExcludesUnavailableModels()
    {
        var comparison = CreateComparison(commonDays: 15);

        // SSA has the best MAE but is unavailable
        // for this particular forecast request.

        var available = new[]
        {
            "seasonalNaive",
            "fourWeekAverage"
        };

        var selected = ForecastMethodSelector.Select(
            available,
            comparison);

        Assert.Equal("fourWeekAverage", selected);
    }

    [Fact]
    public void Select_UsesFallbackWhenValidationIsTooSmall()
    {
        var comparison = CreateComparison(commonDays: 3);

        var available = new[]
        {
            "seasonalNaive",
            "fourWeekAverage",
            "ssa"
        };

        var selected = ForecastMethodSelector.Select(
            available,
            comparison);

        Assert.Equal("fourWeekAverage", selected);
    }

    [Fact]
    public void Select_UsesSsaWhenItIsTheOnlyAvailableModel()
    {
        var selected = ForecastMethodSelector.Select(
            new[] { "ssa" },
            validation: null);

        Assert.Equal("ssa", selected);
    }

    [Fact]
    public void Select_RejectsEmptyAvailableModels()
    {
        Assert.Throws<ArgumentException>(() =>
            ForecastMethodSelector.Select(
                Array.Empty<string>(),
                validation: null));
    }

    private static ForecastComparisonResult CreateComparison(
        int commonDays)
    {
        var scores = new[]
        {
            new ModelEvaluationScore(
                Model: "seasonalNaive",
                Predictions: 20,
                CoveragePercent: 100,
                Mae: 30,
                MaeOnCommonDays: 30),

            new ModelEvaluationScore(
                Model: "fourWeekAverage",
                Predictions: 20,
                CoveragePercent: 100,
                Mae: 20,
                MaeOnCommonDays: 20),

            new ModelEvaluationScore(
                Model: "ssa",
                Predictions: 20,
                CoveragePercent: 100,
                Mae: 10,
                MaeOnCommonDays: 10)
        };

        return new ForecastComparisonResult(
            HistoryDays: 80,
            TrainingDays: 60,
            Horizon: 5,
            Folds: 4,
            TestDays: 20,
            CommonDays: commonDays,
            Models: scores,
            BestModelOnCommonDays: "ssa",
            SsaIntervalCoveragePercent: 95);
    }
}
