using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Features.Forecasting.GetDemandForecast;

public static class GetDemandForecastEndpoint
{
    public static void Map(
        RouteGroupBuilder group,
        string routeNamePrefix)
    {
        group.MapGet("/forecast", Handle)
            .WithName(
                $"{routeNamePrefix}GetDemandForecast")
            .WithSummary(
                "Forecasts future demand using baselines and SSA");
    }

    private static async Task<IResult> Handle(
        int? days,
        string? source,
        string? scenario,
        string? model,
        Guid? menuItemId,
        IQueryHandler<
            GetDemandForecastQuery,
            Result<GetDemandForecastResponse>> handler,
        CancellationToken cancellationToken)
    {
        var query = new GetDemandForecastQuery(
            Days: days ?? 5,
            Source: source,
            Scenario: scenario,
            Model: model,
            MenuItemId: menuItemId);

        var result = await handler.HandleAsync(
            query,
            cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error.Code is
                "Forecast.NoHistory" or
                "Forecast.InsufficientHistory" or
                "Forecast.ModelUnavailable")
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
