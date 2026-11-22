using CampusCanteen.Api.Features.Forecasting.Baselines;

namespace CampusCanteen.Api.Features.Forecasting.Evaluation;

public sealed record BaselineBacktestResult(
    int HistoryDays,
    int TrainingDays,
    int Horizon,
    int Folds,
    int TestDays,
    int SeasonalNaivePredictions,
    double? SeasonalNaiveMae,
    int FourWeekPredictions,
    double? FourWeekAverageMae,
    int CommonDays,
    double? SeasonalNaiveMaeOnCommonDays,
    double? FourWeekAverageMaeOnCommonDays);

public static class BaselineBacktester
{
    public static BaselineBacktestResult Evaluate(
        IReadOnlyList<DailyDemandPoint> history,
        int initialTrainingDays = 60,
        int horizon = 5)
    {
        ArgumentNullException.ThrowIfNull(history);

        if (initialTrainingDays < 20)
        {
            throw new ArgumentOutOfRangeException(
                nameof(initialTrainingDays),
                "At least 20 training days are required.");
        }

        if (horizon is < 1 or > 5)
        {
            throw new ArgumentOutOfRangeException(
                nameof(horizon));
        }

        if (history.Count < initialTrainingDays + horizon)
        {
            throw new ArgumentException(
                "Not enough history for a complete test fold.");
        }

        var ordered = history
            .OrderBy(point => point.Date)
            .ToArray();

        // Exactly one observation per historical date.

        if (ordered
            .Select(point => point.Date)
            .Distinct()
            .Count() != ordered.Length)
        {
            throw new ArgumentException(
                "History contains duplicate dates.");
        }

        if (ordered.Any(point =>
                !double.IsFinite(point.PortionsSold) ||
                point.PortionsSold < 0))
        {
            throw new ArgumentException(
                "Historical portions must be finite and non-negative.");
        }

        var naiveErrors = new List<double>();
        var averageErrors = new List<double>();

        // For a fair head-to-head comparison:
        // collect errors only when BOTH models
        // predict the same evaluation date.

        var pairedNaiveErrors = new List<double>();
        var pairedAverageErrors = new List<double>();

        int folds = 0;

        // Each fold uses an expanding training window
        // and the next complete five-day test period.

        for (int cutoff = initialTrainingDays;
             cutoff + horizon <= ordered.Length;
             cutoff += horizon)
        {
            var training = ordered
                .Take(cutoff)
                .ToArray();

            var test = ordered
                .Skip(cutoff)
                .Take(horizon)
                .ToArray();

            var forecastDates = test
                .Select(point => point.Date)
                .ToArray();

            // Predict using ONLY observations
            // available before this fold.

            var predictions = BaselineForecaster.Predict(
                training,
                forecastDates);

            for (int i = 0; i < test.Length; i++)
            {
                double actual = test[i].PortionsSold;

                var prediction = predictions[i];

                double? naiveError = null;
                double? averageError = null;

                if (prediction.SeasonalNaive is double naive)
                {
                    naiveError = Math.Abs(actual - naive);
                    naiveErrors.Add(naiveError.Value);
                }

                if (prediction.FourWeekAverage is double average)
                {
                    averageError = Math.Abs(actual - average);
                    averageErrors.Add(averageError.Value);
                }

                if (naiveError.HasValue &&
                    averageError.HasValue)
                {
                    pairedNaiveErrors.Add(naiveError.Value);
                    pairedAverageErrors.Add(averageError.Value);
                }
            }

            folds++;
        }

        return new BaselineBacktestResult(
            HistoryDays: ordered.Length,
            TrainingDays: initialTrainingDays,
            Horizon: horizon,
            Folds: folds,
            TestDays: folds * horizon,
            SeasonalNaivePredictions: naiveErrors.Count,
            SeasonalNaiveMae: CalculateMae(naiveErrors),
            FourWeekPredictions: averageErrors.Count,
            FourWeekAverageMae: CalculateMae(averageErrors),
            CommonDays: pairedNaiveErrors.Count,
            SeasonalNaiveMaeOnCommonDays:
                CalculateMae(pairedNaiveErrors),
            FourWeekAverageMaeOnCommonDays:
                CalculateMae(pairedAverageErrors));
    }

    private static double? CalculateMae(
        IReadOnlyList<double> errors)
    {
        return errors.Count == 0
            ? null
            : errors.Average();
    }
}
