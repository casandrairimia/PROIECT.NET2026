using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.MenuItems.GetMenuItems;

public static class GetMenuItemsEndpoint
{
    public static void Map(RouteGroupBuilder group, string routeNamePrefix)
    {
        group.MapGet("/", Handle)
            .WithName($"{routeNamePrefix}GetMenuItems")
            .WithSummary("Gets all menu items");
    }

    private static async Task<Results<Ok<IReadOnlyList<GetMenuItemsResponse>>, BadRequest<string>>> Handle(
        IQueryHandler<GetMenuItemsQuery, Result<GetMenuItemsListResponse>> handler,
        CancellationToken cancellationToken)
    {
        var query = new GetMenuItemsQuery();
        var result = await handler.HandleAsync(query, cancellationToken);

        return ResultHttpMapper.ToGetMenuItemsResult(result);
    }
}
