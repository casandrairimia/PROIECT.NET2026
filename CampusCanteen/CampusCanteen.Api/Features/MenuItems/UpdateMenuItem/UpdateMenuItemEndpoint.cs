using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;

public static class UpdateMenuItemEndpoint
{
    public static void Map(RouteGroupBuilder group, string routeNamePrefix)
    {
        group.MapPut("/{id:guid}", Handle)
            .WithName($"{routeNamePrefix}UpdateMenuItem")
            .WithSummary("Updates a menu item");
    }

    private static async Task<Results<Ok<UpdateMenuItemResponse>, NotFound, BadRequest<string>>> Handle(
        Guid id,
        UpdateMenuItemRequest request,
        ICommandHandler<UpdateMenuItemCommand, Result<UpdateMenuItemResponse>> handler,
        CancellationToken cancellationToken)
    {
        var command = new UpdateMenuItemCommand(id, request.Name, request.Description, request.Price, request.ImageUrl);
        var result = await handler.HandleAsync(command, cancellationToken);
        
        return ResultHttpMapper.ToOkWithValidationResult(result);
    }
}
