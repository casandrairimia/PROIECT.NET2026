using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CampusCanteen.Api.Features.PickupWindows.GetAvailablePickupWindows;

public static class GetAvailablePickupWindowsEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapGet("/", Handle)
            .WithName("GetAvailablePickupWindows")
            .WithSummary("Gets the pickup windows of a date with their free seats");
    }

    private static async Task<Ok<IReadOnlyList<GetAvailablePickupWindowsResponse>>> Handle(
        [FromQuery] DateOnly date,
        IQueryHandler<GetAvailablePickupWindowsQuery, Result<GetAvailablePickupWindowsListResponse>> handler,
        CancellationToken cancellationToken)
    {
        var query = new GetAvailablePickupWindowsQuery(date);
        var result = await handler.HandleAsync(query, cancellationToken);

        return ResultHttpMapper.ToOkResult(result, response => response.Items);
    }
}
