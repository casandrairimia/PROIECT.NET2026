using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;

public static class GetDailyMenusEndpoint
{
    public static void Map(RouteGroupBuilder group, string routeNamePrefix)
    {
        group.MapGet("/", Handle)
            .WithName($"{routeNamePrefix}GetDailyMenus")
            .WithSummary("Gets all daily menus");
    }

    private static async Task<Results<Ok<IReadOnlyList<GetDailyMenusResponse>>, BadRequest<string>>> Handle(
        IQueryHandler<GetDailyMenusQuery, Result<GetDailyMenusListResponse>> handler,
        CancellationToken cancellationToken)
    {
        var query = new GetDailyMenusQuery();
        var result = await handler.HandleAsync(query, cancellationToken);

        return ResultHttpMapper.ToGetDailyMenusResult(result);
    }
}
