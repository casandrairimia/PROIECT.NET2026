using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.MenuItems.CreateMenuItem;

public static class CreateMenuItemEndpoint
{
    public static void Map(RouteGroupBuilder group, string routeNamePrefix)
    {
        group.MapPost("/", Handle)
            .WithName($"{routeNamePrefix}CreateMenuItem")
            .WithSummary("Creates a new menu item");
    }

    private static async Task<Results<Created<CreateMenuItemResponse>, BadRequest<string>, Conflict<string>>> Handle(
        CreateMenuItemRequest request,
        ICommandHandler<CreateMenuItemCommand, Result<CreateMenuItemResponse>> handler,
        HttpRequest httpRequest,
        CancellationToken cancellationToken)
    {
        var command = new CreateMenuItemCommand(
            request.Title,
            request.Description,
            request.Price,
            request.Ingredients,
            request.Allergens,
            request.ImageUrl);

        var result = await handler.HandleAsync(command, cancellationToken);
        var path = httpRequest.Path.ToUriComponent().TrimEnd('/');
        var location = $"{path}/{(result.IsSuccess ? result.Value.Id : Guid.Empty)}";
        
        return ResultHttpMapper.ToCreateResult(result, location);
    }
}
