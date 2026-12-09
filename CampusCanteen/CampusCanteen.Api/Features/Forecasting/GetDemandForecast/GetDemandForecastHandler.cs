
using CampusCanteen.Api.Common.Calendar;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Features.Forecasting.Baselines;
using CampusCanteen.Api.Features.Forecasting.Evaluation;
using CampusCanteen.Api.Features.Forecasting.Ssa;
using CampusCanteen.Api.Features.Reports.GetDailyReport;

namespace CampusCanteen.Api.Features.Forecasting.GetDemandForecast;

public sealed class GetDemandForecastHandler(
    IQueryHandler<
        GetDailyReportQuery,
        Result<GetDailyReportResponse>> dailyReportHandler,
    SsaDemandForecaster ssaForecaster,
    ForecastComparisonBacktester backtester,
    TimeProvider timeProvider,
    TimeZoneInfo timeZone)
    : IQueryHandler<
        GetDemandForecastQuery,
        Result<GetDemandForecastResponse>>
{
    public async Task<Result<GetDemandForecastResponse>>
        HandleAsync(
            GetDemandForecastQuery query,
            CancellationToken cancellationToken = default)
    {
        if (query.Days is < 1 or > 5)
        {
            return Result<GetDemandForecastResponse>.Failure(
                Error.Validation(
                    "Forecast.InvalidHorizon",
                    "Days must be between 1 and 5."));
        }

        if (query.MenuItemId == Guid.Empty)
        {
            return Result<GetDemandForecastResponse>.Failure(
                Error.Validation(
                    "Forecast.InvalidMenuItemId",
                    "menuItemId must not be empty."));
        }

        string? requestedModel =
            query.Model?.Trim().ToLowerInvariant() switch
            {
                null or "" or "auto" => "auto",
                "ssa" => "ssa",
                "seasonalnaive" => "seasonalNaive",
                "fourweekaverage" => "fourWeekAverage",
                _ => null
            };

        if (requestedModel is null)
        {
            return Result<GetDemandForecastResponse>.Failure(
                Error.Validation(
                    "Forecast.InvalidModel",
                    "Model must be auto, ssa, " +
                    "seasonalNaive or fourWeekAverage."));
        }

        var localNow = TimeZoneInfo.ConvertTime(
            timeProvider.GetUtcNow(),
            timeZone);

        var today = DateOnly.FromDateTime(
            localNow.DateTime);

        var historyFrom = today.AddYears(-3);
        var historyTo = today.AddDays(-1);

        var reportResult =
            await dailyReportHandler.HandleAsync(
                new GetDailyReportQuery(
                    From: historyFrom,
                    To: historyTo,
                    MenuItemId: query.MenuItemId,
                    Source: query.Source,
                    Scenario: query.Scenario),
                cancellationToken);

        if (reportResult.IsFailure)
        {
            return Result<GetDemandForecastResponse>.Failure(
                reportResult.Error);
        }

        var report = reportResult.Value;

        if (report.Items.Count == 0)
        {
            return Result<GetDemandForecastResponse>.Failure(
                Error.Validation(
                    "Forecast.NoHistory",
                    "No historical demand observations found."));
        }

        var history = report.Items
            .GroupBy(item => item.Date)
            .Select(group => new DailyDemandPoint(
                group.Key,
                group.Sum(item =>
                    (double)item.PortionsSold)))
            .OrderBy(point => point.Date)
            .ToArray();

        var calendar = new AcademicCalendar();

        var forecastDates = calendar
            .GetNextOperatingDays(today, query.Days)
            .ToArray();

        var baselines = BaselineForecaster.Predict(
            history,
            forecastDates);

        // Only models capable of predicting ALL
        // requested days can be selected.

        var available = new Dictionary<
            string,
            IReadOnlyList<ForecastDayPrediction>>(
                StringComparer.OrdinalIgnoreCase);

        if (baselines.All(point =>
                point.SeasonalNaive.HasValue))
        {
            available["seasonalNaive"] = baselines
                .Select(point => new ForecastDayPrediction(
                    point.Date,
                    point.SeasonalNaive!.Value))
                .ToArray();
        }

        if (baselines.All(point =>
                point.FourWeekAverage.HasValue))
        {
            available["fourWeekAverage"] = baselines
                .Select(point => new ForecastDayPrediction(
                    point.Date,
                    point.FourWeekAverage!.Value))
                .ToArray();
        }

        IReadOnlyList<ForecastDayPrediction> ssaPredictions = [];

        if (history.Length >=
            SsaDemandForecaster.MinimumHistoryDays)
        {
            var ssaResult = ssaForecaster.Forecast(
                history,
                horizon: query.Days);

            ssaPredictions = ssaResult.Predictions
                .Select((prediction, index) =>
                    new ForecastDayPrediction(
                        Date: forecastDates[index],
                        PredictedPortions:
                            prediction.PredictedPortions,
                        LowerBound: prediction.LowerBound,
                        UpperBound: prediction.UpperBound))
                .ToArray();

            available["ssa"] = ssaPredictions;
        }

        if (available.Count == 0)
        {
            return Result<GetDemandForecastResponse>.Failure(
                Error.Validation(
                    "Forecast.InsufficientHistory",
                    "No forecasting method can predict " +
                    "all requested operating days."));
        }

        ForecastComparisonResult? validation = null;

        if (requestedModel == "auto")
        {
            // Evaluate on at most the 80 most recent
            // historical operating days.
            //
            // With 80 points, 60 training days and
            // 5-day folds, this runs 4 SSA backtests.

            var validationHistory = history
                .TakeLast(80)
                .ToArray();

            if (validationHistory.Length >= 65)
            {
                validation = backtester.Evaluate(
                    validationHistory,
                    initialTrainingDays: 60,
                    horizon: 5);
            }
        }
        
        string selectedModel;
        string selectionBasis;

        if (requestedModel == "auto")
        {
            selectedModel = ForecastMethodSelector.Select(
                available.Keys.ToArray(),
                validation);

            bool hasComparableScores =
                validation is { CommonDays: >= 10 } &&
                validation.Models.Any(score =>
                    available.ContainsKey(score.Model) &&
                    score.MaeOnCommonDays.HasValue);

            selectionBasis = hasComparableScores
                ? "Lowest MAE on shared dates in " +
                  "recent walk-forward validation."
                : "Fallback selection because " +
                  "comparable validation data is insufficient.";
        }
        else
        {
            selectedModel = requestedModel;
            selectionBasis = "Explicit model requested by client.";

            if (!available.ContainsKey(selectedModel))
            {
                return Result<GetDemandForecastResponse>.Failure(
                    Error.Validation(
                        "Forecast.ModelUnavailable",
                        $"The requested model '{selectedModel}' " +
                        "cannot predict the complete horizon."));
            }
        }

        var selectedPredictions = available[selectedModel];

        var warnings = new List<string>();

        if (report.Source == "synthetic")
        {
            warnings.Add(
                "Predictions use synthetic demand, " +
                "not actual CampusCanteen sales.");
        }

        if (baselines.Any(point =>
                point.SeasonalNaive is null ||
                point.FourWeekAverage is null))
        {
            warnings.Add(
                "Some baseline predictions are unavailable " +
                "because previous matching weekdays are missing.");
        }

        if (ssaPredictions.Count == 0)
        {
            warnings.Add(
                "SSA requires at least 60 observed operating days.");
        }

        if (requestedModel == "auto" &&
            validation is null ||
            requestedModel == "auto" &&
            validation is { CommonDays: < 10 })
        {
            warnings.Add(
                "Automatic selection used a fallback " +
                "because there are too few shared validation dates.");
        }

        var response = new GetDemandForecastResponse(
            Source: report.Source,
            Scenario: report.Scenario,
            HistoryFrom: history[0].Date,
            HistoryThrough: history[^1].Date,
            Days: query.Days,
            Predictions: baselines,
            Warning: warnings.Count == 0
                ? null
                : string.Join(" ", warnings))
        {
            SelectedModel = selectedModel,

            SelectedPredictions = selectedPredictions,

            SsaPredictions = ssaPredictions,

            SelectionBasis = selectionBasis,

            ValidationCommonDays =
                validation?.CommonDays ?? 0,

            ValidationScores =
                validation?.Models ??
                Array.Empty<ModelEvaluationScore>()
        };

        return Result<GetDemandForecastResponse>.Success(
            response);
    }
}
