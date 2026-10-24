using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Common.Results;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;

public static class GetDailyMenusEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapGet("/", Handle).WithName("GetDailyMenus").WithSummary("Gets all daily menus");
    }

    private static Ok<IReadOnlyList<GetDailyMenusResponse>> Handle(
        IQueryHandler<GetDailyMenusQuery, Result<IReadOnlyList<GetDailyMenusResponse>>> handler,
        CancellationToken cancellationToken)
    {
        var result = handler.Handle(new GetDailyMenusQuery(), cancellationToken);
        return ResultHttpMapper.ToGetDailyMenusResult(result);
    }
}
