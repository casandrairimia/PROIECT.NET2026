using System.Runtime.InteropServices;
using CampusCanteen.Api.Features.Forecasting.Baselines;
using Microsoft.ML;
using Microsoft.ML.Transforms.TimeSeries;

namespace CampusCanteen.Api.Features.Forecasting.Ssa;

public sealed class SsaDemandForecaster
{
    public const int MinimumHistoryDays = 60;

    private static readonly SsaConfiguration[] Configurations =
    [
        new(3, 15),
        new(5, 30),
        new(7, 35),
        new(10, 30),
        new(14, 35)
    ];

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

        var observations = ordered
            .Select(point => new SsaModelInput
            {
                PortionsSold = (float)point.PortionsSold
            })
            .ToArray();

        var configuration = SelectConfiguration(
            observations,
            horizon);

        var prediction = ForecastWithConfiguration(
            observations,
            horizon,
            configuration);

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

    
private static SsaConfiguration SelectConfiguration(
    SsaModelInput[] observations,
    int horizon)
{
    // Use at most the latest 90 observations.
    // Earlier observations remain available
    // for final model training.

    var validation = observations
        .TakeLast(Math.Min(90, observations.Length))
        .ToArray();

    SsaConfiguration? best = null;
    double bestMae = double.MaxValue;

    foreach (var configuration in Configurations)
    {
        var errors = new List<double>();

        // Start with 40 observations so that all
        // current candidate series lengths can
        // be evaluated.

        for (int cutoff = 40;
             cutoff + horizon <= validation.Length;
             cutoff += horizon)
        {
            var training = validation
                .Take(cutoff)
                .ToArray();

            var actual = validation
                .Skip(cutoff)
                .Take(horizon)
                .ToArray();

            if (training.Length <
                configuration.SeriesLength)
            {
                continue;
            }

            try
            {
                var prediction =
                    ForecastWithConfiguration(
                        training,
                        horizon,
                        configuration);

                for (int i = 0; i < horizon; i++)
                {
                    errors.Add(Math.Abs(
                        actual[i].PortionsSold -
                        prediction.Forecast[i]));
                }
            }
            catch (Exception exception) when (
                exception is InvalidOperationException or
                ArgumentException)
            {
                // Skip unsuccessful candidate folds.
                // Keep diagnostics during experimentation.
            }
        }

        if (errors.Count == 0)
            continue;

        double mae = errors.Average();

        if (mae < bestMae)
        {
            bestMae = mae;
            best = configuration;
        }
    }

    return best ?? Configurations[1];
}


    private static SsaModelOutput ForecastWithConfiguration(
        IReadOnlyList<SsaModelInput> observations,
        int horizon,
        SsaConfiguration configuration)
    {
        var mlContext = new MLContext(seed: 42);

        IDataView data =
            mlContext.Data.LoadFromEnumerable(observations);

        var pipeline =
            mlContext.Forecasting.ForecastBySsa(
                outputColumnName:
                    nameof(SsaModelOutput.Forecast),

                inputColumnName:
                    nameof(SsaModelInput.PortionsSold),

                windowSize: configuration.WindowSize,

                seriesLength: configuration.SeriesLength,

                trainSize: observations.Count,

                horizon: horizon,

                confidenceLevel: ConfidenceLevel,

                confidenceLowerBoundColumn:
                    nameof(SsaModelOutput.ConfidenceLowerBound),

                confidenceUpperBoundColumn:
                    nameof(SsaModelOutput.ConfidenceUpperBound)
            );

        var model = pipeline.Fit(data);

        var engine = model.CreateTimeSeriesEngine<
            SsaModelInput,
            SsaModelOutput>(mlContext);

        var prediction = engine.Predict();

        if (prediction.Forecast is null ||
            prediction.ConfidenceLowerBound is null ||
            prediction.ConfidenceUpperBound is null)
        {
            throw new InvalidOperationException(
                "SSA returned an invalid forecast shape.");
        }

        return prediction;
    }

    private static SsaForecastResult ForecastManaged(
        DailyDemandPoint[] ordered,
        int horizon)
    {
        var recent = ordered
            .TakeLast(35)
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

public sealed record SsaConfiguration(
    int WindowSize,
    int SeriesLength);

public sealed class SsaModelOutput
{
    public float[] Forecast { get; set; } = [];

    public float[] ConfidenceLowerBound { get; set; } = [];

    public float[] ConfidenceUpperBound { get; set; } = [];
}
