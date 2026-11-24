using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Features.Forecasting.Evaluation;

public static class CompareForecastModelsEndpoint
{
    public static void Map(
        RouteGroupBuilder group,
        string routeNamePrefix)
    {
        group.MapGet("/forecast/evaluation/compare", Handle)
            .WithName(
                $"{routeNamePrefix}CompareForecastModels")
            .WithSummary(
                "Compares SSA with two baseline forecasting methods");
    }

    private static async Task<IResult> Handle(
        DateOnly from,
        DateOnly to,
        string? source,
        string? scenario,
        int? trainingDays,
        IQueryHandler<
            CompareForecastModelsQuery,
            Result<CompareForecastModelsResponse>> handler,
        CancellationToken cancellationToken)
    {
        var query = new CompareForecastModelsQuery(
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
                "Comparison.InsufficientHistory")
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