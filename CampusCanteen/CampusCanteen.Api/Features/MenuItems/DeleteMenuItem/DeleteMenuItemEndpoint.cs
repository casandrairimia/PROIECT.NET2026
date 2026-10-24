using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Common.Results;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.MenuItems.DeleteMenuItem;

public static class DeleteMenuItemEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapDelete("/{id:guid}", Handle)
            .WithName("DeleteMenuItem")
            .WithSummary("Deletes a menu item that is not referenced by a daily menu");
    }

    private static Results<NoContent, NotFound<DeleteMenuItemResponse>, BadRequest<DeleteMenuItemResponse>> Handle(
        [AsParameters] DeleteMenuItemRequest request,
        ICommandHandler<DeleteMenuItemCommand, Result<bool>> handler,
        CancellationToken cancellationToken)
    {
        var command = new DeleteMenuItemCommand(request.Id);
        var result = handler.Handle(command, cancellationToken);
        return ResultHttpMapper.ToDeleteMenuItemResult(result);
    }
}
