using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.MenuItems.GetMenuItemById;

public static class GetMenuItemByIdEndpoint
{
    public static void Map(RouteGroupBuilder group, string routeNamePrefix)
    {
        group.MapGet("/{id:guid}", Handle)
            .WithName($"{routeNamePrefix}GetMenuItemById")
            .WithSummary("Gets a menu item by ID");
    }

    private static async Task<Results<Ok<GetMenuItemByIdResponse>, NotFound>> Handle(
        Guid id,
        IQueryHandler<GetMenuItemByIdQuery, Result<GetMenuItemByIdResponse>> handler,
        CancellationToken cancellationToken)
    {
        var query = new GetMenuItemByIdQuery(id);
        var result = await handler.HandleAsync(query, cancellationToken);
        
        return ResultHttpMapper.ToGetByIdResult(result);
    }
}
