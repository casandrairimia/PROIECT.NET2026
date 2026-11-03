using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CampusCanteen.Api.Features.KitchenOrders.GetKitchenPortionsSummary;

public static class GetKitchenPortionsSummaryEndpoint
{
    public static void Map(RouteGroupBuilder group, string routeNamePrefix)
    {
        group.MapGet("/summary", Handle)
            .WithName($"{routeNamePrefix}GetKitchenPortionsSummary")
            .WithSummary("Summarizes non-cancelled portions by dish for a pickup window");
    }

    private static async Task<Results<Ok<GetKitchenPortionsSummaryResponse>, NotFound, BadRequest<string>, Conflict<string>>> Handle(
        [FromQuery] DateTimeOffset startsAt,
        IQueryHandler<GetKitchenPortionsSummaryQuery, Result<GetKitchenPortionsSummaryResponse>> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetKitchenPortionsSummaryQuery(startsAt), cancellationToken);
        return ResultHttpMapper.ToOkWithValidationAndConflictResult(result);
    }
}
