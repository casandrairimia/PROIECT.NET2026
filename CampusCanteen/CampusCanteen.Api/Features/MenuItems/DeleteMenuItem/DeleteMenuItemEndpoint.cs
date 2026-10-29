using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.MenuItems.DeleteMenuItem;

public static class DeleteMenuItemEndpoint
{
    public static void Map(RouteGroupBuilder group, string routeNamePrefix)
    {
        group.MapDelete("/{id:guid}", Handle)
            .WithName($"{routeNamePrefix}DeleteMenuItem")
            .WithSummary("Deletes a menu item");
    }

    private static async Task<Results<NoContent, NotFound<DeleteMenuItemResponse>, BadRequest<DeleteMenuItemResponse>>> Handle(
        Guid id,
        ICommandHandler<DeleteMenuItemCommand, Result<bool>> handler,
        CancellationToken cancellationToken)
    {
        var command = new DeleteMenuItemCommand(id);
        var result = await handler.HandleAsync(command, cancellationToken);

        return ResultHttpMapper.ToDeleteResult(result, msg => new DeleteMenuItemResponse(msg));
    }
}
