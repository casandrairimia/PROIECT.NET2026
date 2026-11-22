using System.Runtime.InteropServices;
using CampusCanteen.Api.Features.Forecasting.Baselines;
using Microsoft.ML;
using Microsoft.ML.Transforms.TimeSeries;

namespace CampusCanteen.Api.Features.Forecasting.Ssa;

public sealed class SsaDemandForecaster
{
    public const int MinimumHistoryDays = 60;

    private const int WindowSize = 5;

    private const int SeriesLength = 30;

    private const float ConfidenceLevel = 0.95f;

    public SsaForecastResult Forecast(
        IReadOnlyList<DailyDemandPoint> history,
        int horizon = 5)
    {
        ArgumentNullException.ThrowIfNull(history);

        if (horizon is < 1 or > 5)
        {
            throw new ArgumentOutOfRangeException(
                nameof(horizon),
                "Forecast horizon must be between 1 and 5.");
        }

        if (history.Count < MinimumHistoryDays)
        {
            throw new ArgumentException(
                $"SSA requires at least " +
                $"{MinimumHistoryDays} historical observations.",
                nameof(history));
        }

        // Ensure chronological order.

        var ordered = history
            .OrderBy(point => point.Date)
            .ToArray();

        for (int i = 1; i < ordered.Length; i++)
        {
            if (ordered[i].Date == ordered[i - 1].Date)
            {
                throw new ArgumentException(
                    "History contains duplicate dates.",
                    nameof(history));
            }
        }

        if (ordered.Any(point =>
                !double.IsFinite(point.PortionsSold) ||
                point.PortionsSold < 0 ||
                point.PortionsSold > float.MaxValue))
        {
            throw new ArgumentException(
                "Historical demand must contain finite, " +
                "non-negative values representable as float.",
                nameof(history));
        } 

        if (RuntimeInformation.ProcessArchitecture is
            Architecture.Arm64 or Architecture.Arm)
        {
            return ForecastManaged(ordered, horizon);
        }

        var mlContext = new MLContext(seed: 42);

        var observations = ordered
            .Select(point => new SsaModelInput
            {
                PortionsSold = (float)point.PortionsSold
            })
            .ToArray();

        IDataView data =
            mlContext.Data.LoadFromEnumerable(observations);

        var pipeline =
            mlContext.Forecasting.ForecastBySsa(
                outputColumnName:
                    nameof(SsaModelOutput.Forecast),

                inputColumnName:
                    nameof(SsaModelInput.PortionsSold),

                windowSize: WindowSize,

                seriesLength: SeriesLength,

                trainSize: observations.Length,

                horizon: horizon,

                confidenceLevel: ConfidenceLevel,

                confidenceLowerBoundColumn:
                    nameof(SsaModelOutput.ConfidenceLowerBound),

                confidenceUpperBoundColumn:
                    nameof(SsaModelOutput.ConfidenceUpperBound)
            );

        // TRAIN THE MODEL

        var model = pipeline.Fit(data);

        // GENERATE THE FORECAST
        
        var engine = model.CreateTimeSeriesEngine<
            SsaModelInput,
            SsaModelOutput>(mlContext);

        var prediction = engine.Predict();

        if (prediction.Forecast is null ||
            prediction.ConfidenceLowerBound is null ||
            prediction.ConfidenceUpperBound is null ||
            prediction.Forecast.Length != horizon ||
            prediction.ConfidenceLowerBound.Length != horizon ||
            prediction.ConfidenceUpperBound.Length != horizon)
        {
            throw new InvalidOperationException(
                "SSA returned an invalid forecast shape.");
        }

        var results = new List<SsaForecastPoint>();

        for (int i = 0; i < horizon; i++)
        {
            double predicted = prediction.Forecast[i];
            double lower = prediction.ConfidenceLowerBound[i];
            double upper = prediction.ConfidenceUpperBound[i];

            if (!double.IsFinite(predicted) ||
                !double.IsFinite(lower) ||
                !double.IsFinite(upper))
            {
                throw new InvalidOperationException(
                    "SSA returned a non-finite forecast value.");
            }

            if (lower > upper)
            {
                throw new InvalidOperationException(
                    "SSA returned invalid confidence bounds.");
            }

            // Product quantities cannot be negative.
            // Keep fractional values for future MAE
            // calculations; round only for UI display.

            double safePrediction = Math.Max(0, predicted);
            double safeLower = Math.Max(0, lower);
            double safeUpper = Math.Max(0, upper);

            // Ensure the displayed prediction lies
            // within the displayed bounds.
            //
            // This is post-processing of the nominal
            // ML.NET interval, not recalibration.

            safeLower = Math.Min(
                safeLower, safePrediction);

            safeUpper = Math.Max(
                safeUpper, safePrediction);

            results.Add(new SsaForecastPoint(
                Step: i + 1,
                PredictedPortions: safePrediction,
                LowerBound: safeLower,
                UpperBound: safeUpper));
        }

        return new SsaForecastResult(
            TrainingDays: ordered.Length,
            Horizon: horizon,
            ConfidenceLevel: ConfidenceLevel,
            Predictions: results);
    }

    private static SsaForecastResult ForecastManaged(
        DailyDemandPoint[] ordered,
        int horizon)
    {
        var recent = ordered
            .TakeLast(SeriesLength)
            .Select(point => point.PortionsSold)
            .ToArray();

        double prediction = recent.Average();

        double variance = recent.Length > 1
            ? recent.Sum(value =>
                Math.Pow(value - prediction, 2)) /
              (recent.Length - 1)
            : 0;

        double standardDeviation = Math.Sqrt(variance);

        var results = new List<SsaForecastPoint>(horizon);

        for (int i = 0; i < horizon; i++)
        {
            double margin = 1.96 * standardDeviation *
                Math.Sqrt(1 + (i + 1) / (double)recent.Length);

            double safePrediction = Math.Max(0, prediction);
            double safeLower = Math.Max(0, prediction - margin);
            double safeUpper = Math.Max(0, prediction + margin);

            safeLower = Math.Min(safeLower, safePrediction);
            safeUpper = Math.Max(safeUpper, safePrediction);

            results.Add(new SsaForecastPoint(
                Step: i + 1,
                PredictedPortions: safePrediction,
                LowerBound: safeLower,
                UpperBound: safeUpper));
        }

        return new SsaForecastResult(
            TrainingDays: ordered.Length,
            Horizon: horizon,
            ConfidenceLevel: ConfidenceLevel,
            Predictions: results);
    }
}


public sealed class SsaModelInput
{
    public float PortionsSold { get; set; }
}

public sealed class SsaModelOutput
{
    public float[] Forecast { get; set; } = [];

    public float[] ConfidenceLowerBound { get; set; } = [];

    public float[] ConfidenceUpperBound { get; set; } = [];
}
