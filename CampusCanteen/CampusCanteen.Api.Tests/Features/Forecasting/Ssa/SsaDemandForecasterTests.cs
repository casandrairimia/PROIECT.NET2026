
using CampusCanteen.Api.Features.Forecasting.Baselines;
using CampusCanteen.Api.Features.Forecasting.Ssa;
using Xunit;

namespace CampusCanteen.Api.Tests.Features.Forecasting.Ssa;

public sealed class SsaDemandForecasterTests
{
    private readonly SsaDemandForecaster _forecaster = new();

    [Fact]
    public void Forecast_ReturnsFivePredictions()
    {
        var history = GenerateHistory(100);

        var result = _forecaster.Forecast(
            history,
            horizon: 5);

        Assert.Equal(100, result.TrainingDays);
        Assert.Equal(5, result.Horizon);
        Assert.Equal(0.95, result.ConfidenceLevel, 5);

        Assert.Equal(5, result.Predictions.Count);

        for (int i = 0; i < 5; i++)
        {
            Assert.Equal(
                i + 1,
                result.Predictions[i].Step);

            Assert.True(
                double.IsFinite(
                    result.Predictions[i].PredictedPortions));
        }
    }

    [Fact]
    public void Forecast_ReturnsValidConfidenceIntervals()
    {
        var history = GenerateHistory(100);

        var result = _forecaster.Forecast(
            history,
            horizon: 5);

        foreach (var prediction in result.Predictions)
        {
            Assert.True(prediction.LowerBound >= 0);

            Assert.True(
                prediction.PredictedPortions >=
                prediction.LowerBound);

            Assert.True(
                prediction.UpperBound >=
                prediction.PredictedPortions);

            Assert.True(
                double.IsFinite(prediction.UpperBound));
        }
    }

    [Fact]
    public void Forecast_RejectsInsufficientHistory()
    {
        var history = GenerateHistory(20);

        Assert.Throws<ArgumentException>(() =>
            _forecaster.Forecast(history, horizon: 5));
    }

    [Fact]
    public void Forecast_RejectsInvalidHorizon()
    {
        var history = GenerateHistory(100);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _forecaster.Forecast(history, horizon: 0));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _forecaster.Forecast(history, horizon: 6));
    }

    [Fact]
    public void Forecast_RejectsDuplicateDates()
    {
        var history = GenerateHistory(100).ToList();

        history.Add(history[0]);

        Assert.Throws<ArgumentException>(() =>
            _forecaster.Forecast(history, horizon: 5));
    }

    [Fact]
    public void Forecast_RejectsNegativeDemand()
    {
        var history = GenerateHistory(100).ToArray();

        history[10] = history[10] with
        {
            PortionsSold = -25
        };

        Assert.Throws<ArgumentException>(() =>
            _forecaster.Forecast(history, horizon: 5));
    }

    // Generate a deterministic weekly pattern.
    // This is test input, not actual CampusCanteen data.

    private static DailyDemandPoint[] GenerateHistory(
        int count)
    {
        double[] weekdayDemand =
        [
            350, 320, 390, 360, 280
        ];

        var history = new List<DailyDemandPoint>();

        var date = new DateOnly(2026, 3, 2);

        while (history.Count < count)
        {
            if (date.DayOfWeek is not
                (DayOfWeek.Saturday or DayOfWeek.Sunday))
            {
                int weekday = history.Count % 5;

                double portions =
                    weekdayDemand[weekday]
                    + history.Count * 0.1;

                history.Add(new DailyDemandPoint(
                    date,
                    portions));
            }

            date = date.AddDays(1);
        }

        return history.ToArray();
    }
}
