
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Features.Forecasting.Baselines;
using CampusCanteen.Api.Features.Reports.GetDailyReport;

namespace CampusCanteen.Api.Features.Forecasting.Evaluation;

public sealed class CompareForecastModelsHandler(
    IQueryHandler<
        GetDailyReportQuery,
        Result<GetDailyReportResponse>> reportHandler,
    ForecastComparisonBacktester backtester,
    TimeProvider timeProvider,
    TimeZoneInfo timeZone)
    : IQueryHandler<
        CompareForecastModelsQuery,
        Result<CompareForecastModelsResponse>>
{
    public async Task<Result<CompareForecastModelsResponse>>
        HandleAsync(
            CompareForecastModelsQuery query,
            CancellationToken cancellationToken = default)
    {
        if (query.From == default ||
            query.To == default ||
            query.From > query.To)
        {
            return Result<CompareForecastModelsResponse>.Failure(
                Error.Validation(
                    "Comparison.InvalidPeriod",
                    "Invalid comparison period."));
        }

        if (query.TrainingDays < 60 ||
            query.TrainingDays > 500)
        {
            return Result<CompareForecastModelsResponse>.Failure(
                Error.Validation(
                    "Comparison.InvalidTrainingDays",
                    "TrainingDays must be between 60 and 500."));
        }
        
        var now = TimeZoneInfo.ConvertTime(
            timeProvider.GetUtcNow(),
            timeZone);

        var today = DateOnly.FromDateTime(now.DateTime);

        if (query.To >= today)
        {
            return Result<CompareForecastModelsResponse>.Failure(
                Error.Validation(
                    "Comparison.FuturePeriod",
                    "The comparison period must end before today."));
        }

        var reportResult = await reportHandler.HandleAsync(
            new GetDailyReportQuery(
                From: query.From,
                To: query.To,
                MenuItemId: null,
                Source: query.Source,
                Scenario: query.Scenario),
            cancellationToken);

        if (reportResult.IsFailure)
        {
            return Result<CompareForecastModelsResponse>.Failure(
                reportResult.Error);
        }

        var report = reportResult.Value;

        var history = report.Items
            .GroupBy(item => item.Date)
            .Select(group => new DailyDemandPoint(
                group.Key,
                group.Sum(item =>
                    (double)item.PortionsSold)))
            .OrderBy(point => point.Date)
            .ToArray();

        const int horizon = 5;

        if (history.Length < query.TrainingDays + horizon)
        {
            return Result<CompareForecastModelsResponse>.Failure(
                Error.Validation(
                    "Comparison.InsufficientHistory",
                    "Not enough operating-day observations " +
                    "for SSA walk-forward evaluation."));
        }

        var comparison = backtester.Evaluate(
            history,
            initialTrainingDays: query.TrainingDays,
            horizon: horizon);

        string? warning = report.Source == "synthetic"
            ? "These accuracy scores use synthetic demand. " +
              "They do not establish accuracy on real sales."
            : null;

        return Result<CompareForecastModelsResponse>.Success(
            new CompareForecastModelsResponse(
                Source: report.Source,
                Scenario: report.Scenario,
                HistoryFrom: history[0].Date,
                HistoryThrough: history[^1].Date,
                Comparison: comparison,
                Warning: warning));
    }
}
