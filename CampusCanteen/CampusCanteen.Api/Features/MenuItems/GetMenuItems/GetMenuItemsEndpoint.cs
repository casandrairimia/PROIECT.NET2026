using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Common.Results;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.MenuItems.GetMenuItems;

public static class GetMenuItemsEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapGet("/", Handle)
            .WithName("GetMenuItems")
            .WithSummary("Gets all menu items");
    }

    private static Ok<IReadOnlyList<GetMenuItemsResponse>> Handle(
        IQueryHandler<GetMenuItemsQuery, Result<IReadOnlyList<GetMenuItemsResponse>>> handler,
        CancellationToken cancellationToken)
    {
        var result = handler.Handle(new GetMenuItemsQuery(), cancellationToken);
        return ResultHttpMapper.ToGetMenuItemsResult(result);
    }
}
