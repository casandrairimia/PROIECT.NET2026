using CampusCanteen.Api.Features.Forecasting.Evaluation;

namespace CampusCanteen.Api.Features.Forecasting.GetDemandForecast;

public static class ForecastMethodSelector
{
    public static string Select(
        IReadOnlyCollection<string> availableModels,
        ForecastComparisonResult? validation)
    {
        ArgumentNullException.ThrowIfNull(availableModels);

        if (availableModels.Count == 0)
        {
            throw new ArgumentException(
                "No forecast methods are available.",
                nameof(availableModels));
        }

        var available = new HashSet<string>(
            availableModels,
            StringComparer.OrdinalIgnoreCase);

        if (validation is { CommonDays: >= 10 })
        {
            var best = validation.Models
                .Where(score =>
                    available.Contains(score.Model) &&
                    score.MaeOnCommonDays.HasValue)
                .OrderBy(score =>
                    score.MaeOnCommonDays!.Value)
                .ThenBy(score => Priority(score.Model))
                .FirstOrDefault();

            if (best is not null)
            {
                return best.Model;
            }
        }

        // When validation is unavailable or too small,
        // use a deterministic fallback.
        //
        // We prefer the simpler seasonal average
        // rather than automatically declaring SSA best.

        foreach (string model in new[]
                 {
                     "fourWeekAverage",
                     "seasonalNaive",
                     "ssa"
                 })
        {
            if (available.Contains(model))
            {
                return model;
            }
        }

        throw new ArgumentException(
            "No supported forecast methods are available.",
            nameof(availableModels));
    }

    private static int Priority(string model)
    {
        return model switch
        {
            "seasonalNaive" => 0,
            "fourWeekAverage" => 1,
            "ssa" => 2,
            _ => 3
        };
    }
}
