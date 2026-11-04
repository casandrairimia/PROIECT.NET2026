using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Reports.GetOrderReport;

public static class GetOrderReportEndpoint
{
    public static void Map(
        RouteGroupBuilder group,
        string routeNamePrefix)
    {
        group.MapGet("/orders", Handle)
            .WithName($"{routeNamePrefix}GetOrderReport")
            .WithSummary("Gets the canteen order report for a date range");
    }

    private static async Task<
        Results<Ok<OrderReportData>, BadRequest<string>>> Handle(
        DateOnly from,
        DateOnly to,
        IQueryHandler<GetOrderReportQuery, Result<OrderReportData>> handler,
        CancellationToken cancellationToken)
    {
        var query = new GetOrderReportQuery(from, to);
        var result = await handler.HandleAsync(query, cancellationToken);

        if (result.IsFailure)
            return TypedResults.BadRequest(result.Error.Message);

        return TypedResults.Ok(result.Value);
    }
}