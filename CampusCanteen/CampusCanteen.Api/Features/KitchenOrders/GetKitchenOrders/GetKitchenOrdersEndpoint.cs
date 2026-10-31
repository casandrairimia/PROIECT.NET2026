using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CampusCanteen.Api.Features.KitchenOrders.GetKitchenOrders;

public static class GetKitchenOrdersEndpoint
{
    public static void Map(RouteGroupBuilder group, string routeNamePrefix)
    {
        group.MapGet("/", Handle)
            .WithName($"{routeNamePrefix}GetKitchenOrders")
            .WithSummary("Lists the orders and preparation details of a pickup window");
    }

    private static async Task<Results<Ok<GetKitchenOrdersResponse>, NotFound, BadRequest<string>, Conflict<string>>> Handle(
        [FromQuery] DateTimeOffset startsAt,
        IQueryHandler<GetKitchenOrdersQuery, Result<GetKitchenOrdersResponse>> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetKitchenOrdersQuery(startsAt), cancellationToken);
        return ResultHttpMapper.ToOkWithValidationAndConflictResult(result);
    }
}
