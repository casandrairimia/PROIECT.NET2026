using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Reports.GetDailyReport;

public static class GetDailyReportEndpoint
{
    public static void Map(
        RouteGroupBuilder group,
        string routeNamePrefix)
    {
        group.MapGet("/daily", Handle)
            .WithName($"{routeNamePrefix}GetDailyReport")
            .WithSummary(
                "Gets daily demand from real or synthetic data");
    }

    private static async Task<
        Results<
            Ok<GetDailyReportResponse>,
            BadRequest<string>>> Handle(
        DateOnly from,
        DateOnly to,
        Guid? menuItemId,
        string? source,
        string? scenario,
        IQueryHandler<
            GetDailyReportQuery,
            Result<GetDailyReportResponse>> handler,
        CancellationToken cancellationToken)
    {
        var query = new GetDailyReportQuery(
            from,
            to,
            menuItemId,
            source,
            scenario);

        var result = await handler.HandleAsync(
            query,
            cancellationToken);

        if (result.IsFailure)
        {
            return TypedResults.BadRequest(
                result.Error.Message);
        }

        return TypedResults.Ok(result.Value);
    }
}