using CampusCanteen.Api.Features.Forecasting.Baselines;
using CampusCanteen.Api.Features.Forecasting.Ssa;

namespace CampusCanteen.Api.Features.Forecasting.Evaluation;

public sealed record ModelEvaluationScore(
    string Model,
    int Predictions,
    double CoveragePercent,
    double? Mae,
    double? MaeOnCommonDays);

public sealed record ForecastComparisonResult(
    int HistoryDays,
    int TrainingDays,
    int Horizon,
    int Folds,
    int TestDays,
    int CommonDays,
    IReadOnlyList<ModelEvaluationScore> Models,
    string? BestModelOnCommonDays,
    double SsaIntervalCoveragePercent);

public sealed class ForecastComparisonBacktester(
    SsaDemandForecaster ssaForecaster)
{
    public ForecastComparisonResult Evaluate(
        IReadOnlyList<DailyDemandPoint> history,
        int initialTrainingDays = 60,
        int horizon = 5)
    {
        ArgumentNullException.ThrowIfNull(history);

        if (initialTrainingDays <
            SsaDemandForecaster.MinimumHistoryDays)
        {
            throw new ArgumentOutOfRangeException(
                nameof(initialTrainingDays),
                "SSA requires at least 60 training observations.");
        }

        if (horizon is < 1 or > 5)
        {
            throw new ArgumentOutOfRangeException(
                nameof(horizon),
                "Horizon must be between 1 and 5.");
        }

        var ordered = history
            .OrderBy(point => point.Date)
            .ToArray();

        if (ordered.Length < initialTrainingDays + horizon)
        {
            throw new ArgumentException(
                "Not enough history for one complete test fold.",
                nameof(history));
        }

        if (ordered.Select(p => p.Date).Distinct().Count()
            != ordered.Length)
        {
            throw new ArgumentException(
                "Historical dates must be unique.",
                nameof(history));
        }

        if (ordered.Any(point =>
                !double.IsFinite(point.PortionsSold) ||
                point.PortionsSold < 0 ||
                point.PortionsSold > float.MaxValue))
        {
            throw new ArgumentException(
                "Historical demand must be finite, " +
                "non-negative and representable as float.",
                nameof(history));
        }

        var naiveErrors = new List<double>();
        var averageErrors = new List<double>();
        var ssaErrors = new List<double>();

        var commonNaiveErrors = new List<double>();
        var commonAverageErrors = new List<double>();
        var commonSsaErrors = new List<double>();

        int folds = 0;
        int ssaIntervalsContainingActual = 0;
        
        for (int cutoff = initialTrainingDays;
             cutoff + horizon <= ordered.Length;
             cutoff += horizon)
        {
            var training = ordered
                .Take(cutoff)
                .ToArray();

            // The next 5 operating days are hidden
            // from all forecasting algorithms.

            var test = ordered
                .Skip(cutoff)
                .Take(horizon)
                .ToArray();

            var forecastDates = test
                .Select(point => point.Date)
                .ToArray();

            var baselinePredictions =
                BaselineForecaster.Predict(
                    training,
                    forecastDates);

            var ssaResult = ssaForecaster.Forecast(
                training,
                horizon);

            var ssaPredictions = ssaResult.Predictions;

            for (int i = 0; i < test.Length; i++)
            {
                double actual = test[i].PortionsSold;

                var baseline = baselinePredictions[i];
                var ssa = ssaPredictions[i];

                // SSA provides a point prediction
                // for every target operating day.

                double ssaError = Math.Abs(
                    actual - ssa.PredictedPortions);

                ssaErrors.Add(ssaError);

                if (actual >= ssa.LowerBound &&
                    actual <= ssa.UpperBound)
                {
                    ssaIntervalsContainingActual++;
                }

                double? naiveError = null;

                if (baseline.SeasonalNaive is double naive)
                {
                    naiveError = Math.Abs(actual - naive);
                    naiveErrors.Add(naiveError.Value);
                }

                double? averageError = null;

                if (baseline.FourWeekAverage is double average)
                {
                    averageError = Math.Abs(actual - average);
                    averageErrors.Add(averageError.Value);
                }
                
                if (naiveError.HasValue &&
                    averageError.HasValue)
                {
                    commonNaiveErrors.Add(naiveError.Value);
                    commonAverageErrors.Add(averageError.Value);
                    commonSsaErrors.Add(ssaError);
                }
            }

            folds++;
        }

        int testDays = folds * horizon;

        var scores = new List<ModelEvaluationScore>
        {
            BuildScore(
                "seasonalNaive",
                naiveErrors,
                commonNaiveErrors,
                testDays),

            BuildScore(
                "fourWeekAverage",
                averageErrors,
                commonAverageErrors,
                testDays),

            BuildScore(
                "ssa",
                ssaErrors,
                commonSsaErrors,
                testDays)
        };

        string? bestModel = commonNaiveErrors.Count == 0
            ? null
            : scores
                .OrderBy(score =>
                    score.MaeOnCommonDays)
                .First()
                .Model;

        double intervalCoveragePercent =
            100.0 * ssaIntervalsContainingActual
            / ssaErrors.Count;

        return new ForecastComparisonResult(
            HistoryDays: ordered.Length,
            TrainingDays: initialTrainingDays,
            Horizon: horizon,
            Folds: folds,
            TestDays: testDays,
            CommonDays: commonNaiveErrors.Count,
            Models: scores,
            BestModelOnCommonDays: bestModel,
            SsaIntervalCoveragePercent:
                intervalCoveragePercent);
    }

    private static ModelEvaluationScore BuildScore(
        string model,
        List<double> errors,
        List<double> commonErrors,
        int testDays)
    {
        return new ModelEvaluationScore(
            Model: model,
            Predictions: errors.Count,
            CoveragePercent: 100.0 * errors.Count / testDays,
            Mae: CalculateMae(errors),
            MaeOnCommonDays: CalculateMae(commonErrors));
    }

    private static double? CalculateMae(
        IReadOnlyList<double> errors)
    {
        return errors.Count == 0
            ? null
            : errors.Average();
    }
}
