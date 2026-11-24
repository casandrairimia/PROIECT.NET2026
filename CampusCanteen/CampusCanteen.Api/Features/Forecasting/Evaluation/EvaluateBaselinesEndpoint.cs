using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Features.Forecasting.Evaluation;

public static class EvaluateBaselinesEndpoint
{
    public static void Map(
        RouteGroupBuilder group,
        string routeNamePrefix)
    {
        group.MapGet("/forecast/evaluation", Handle)
            .WithName(
                $"{routeNamePrefix}EvaluateBaselines")
            .WithSummary(
                "Evaluates baseline forecasts using historical data");
    }

    private static async Task<IResult> Handle(
        DateOnly from,
        DateOnly to,
        string? source,
        string? scenario,
        int? trainingDays,
        IQueryHandler<
            EvaluateBaselinesQuery,
            Result<EvaluateBaselinesResponse>> handler,
        CancellationToken cancellationToken)
    {
        var query = new EvaluateBaselinesQuery(
            From: from,
            To: to,
            Source: source,
            Scenario: scenario,
            TrainingDays: trainingDays ?? 60);

        var result = await handler.HandleAsync(
            query,
            cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error.Code ==
                "Evaluation.InsufficientHistory")
            {
                return TypedResults.UnprocessableEntity(
                    result.Error.Message);
            }

            return TypedResults.BadRequest(
                result.Error.Message);
        }

        return TypedResults.Ok(result.Value);
    }
}