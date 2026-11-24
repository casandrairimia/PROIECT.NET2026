namespace CampusCanteen.Api.Features.Forecasting.Baselines;

public static class BaselineForecaster
{
    public static IReadOnlyList<BaselinePrediction> Predict(
        IReadOnlyList<DailyDemandPoint> history,
        IReadOnlyList<DateOnly> forecastDates)
    {
        ArgumentNullException.ThrowIfNull(history);
        ArgumentNullException.ThrowIfNull(forecastDates);

        if (forecastDates.Count == 0)
            throw new ArgumentException(
                "At least one forecast date is required.");

        var firstForecastDate = forecastDates.Min();

        if (history.Any(x => x.Date >= firstForecastDate))
            throw new ArgumentException(
                "Historical observations must precede " +
                "the forecast period.");

        var sales = history.ToDictionary(
            x => x.Date,
            x => x.PortionsSold);

        var predictions = new List<BaselinePrediction>();

        foreach (var targetDate in forecastDates)
        {
            // BASELINE 1:
            // Same weekday from the previous week.

            var lastWeekDate = targetDate.AddDays(-7);

            double? seasonalNaive =
                sales.TryGetValue(lastWeekDate, out var lastWeek)
                    ? lastWeek
                    : null;

            // BASELINE 2:
            // Average from the previous four
            // corresponding weekdays.

            var previousWeeks = new List<double>();

            for (int week = 1; week <= 4; week++)
            {
                var previousDate =
                    targetDate.AddDays(-7 * week);

                if (sales.TryGetValue(
                        previousDate,
                        out var portions))
                {
                    previousWeeks.Add(portions);
                }
            }

            // Require at least two observations.

            double? fourWeekAverage =
                previousWeeks.Count >= 2
                    ? previousWeeks.Average()
                    : null;

            predictions.Add(new BaselinePrediction(
                targetDate,
                seasonalNaive,
                fourWeekAverage,
                previousWeeks.Count));
        }

        return predictions;
    }
}