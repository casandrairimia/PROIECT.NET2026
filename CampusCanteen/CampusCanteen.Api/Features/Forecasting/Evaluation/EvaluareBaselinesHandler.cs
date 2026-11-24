using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Features.Forecasting.Baselines;
using CampusCanteen.Api.Features.Reports.GetDailyReport;

namespace CampusCanteen.Api.Features.Forecasting.Evaluation;

public sealed class EvaluateBaselinesHandler(
    IQueryHandler<
        GetDailyReportQuery,
        Result<GetDailyReportResponse>> reportHandler,
    TimeProvider timeProvider,
    TimeZoneInfo timeZone)
    : IQueryHandler<
        EvaluateBaselinesQuery,
        Result<EvaluateBaselinesResponse>>
{
    public async Task<Result<EvaluateBaselinesResponse>>
        HandleAsync(
            EvaluateBaselinesQuery query,
            CancellationToken cancellationToken = default)
    {
        if (query.From == default ||
            query.To == default ||
            query.From > query.To)
        {
            return Result<EvaluateBaselinesResponse>.Failure(
                Error.Validation(
                    "Evaluation.InvalidPeriod",
                    "Invalid evaluation period."));
        }

        if (query.TrainingDays < 20 ||
            query.TrainingDays > 500)
        {
            return Result<EvaluateBaselinesResponse>.Failure(
                Error.Validation(
                    "Evaluation.InvalidTrainingDays",
                    "TrainingDays must be between 20 and 500."));
        }
        
        var now = TimeZoneInfo.ConvertTime(
            timeProvider.GetUtcNow(),
            timeZone);

        var today = DateOnly.FromDateTime(now.DateTime);

        if (query.To >= today)
        {
            return Result<EvaluateBaselinesResponse>.Failure(
                Error.Validation(
                    "Evaluation.FuturePeriod",
                    "The evaluation period must end before today."));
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
            return Result<EvaluateBaselinesResponse>.Failure(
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
            return Result<EvaluateBaselinesResponse>.Failure(
                Error.Validation(
                    "Evaluation.InsufficientHistory",
                    "Not enough observed days for evaluation."));
        }
        
        var evaluation = BaselineBacktester.Evaluate(
            history,
            initialTrainingDays: query.TrainingDays,
            horizon: horizon);
        
        string? warning = report.Source == "synthetic"
            ? "Results are evaluated on synthetic data, " +
              "not actual CampusCanteen sales."
            : null;

        return Result<EvaluateBaselinesResponse>.Success(
            new EvaluateBaselinesResponse(
                Source: report.Source,
                Scenario: report.Scenario,
                HistoryFrom: history[0].Date,
                HistoryThrough: history[^1].Date,
                Evaluation: evaluation,
                Warning: warning));
    }
}
