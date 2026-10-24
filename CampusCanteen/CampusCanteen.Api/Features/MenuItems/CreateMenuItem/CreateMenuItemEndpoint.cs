using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Common.Results;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.MenuItems.CreateMenuItem;

public static class CreateMenuItemEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/", Handle);
    }

    private static Results<Created<CreateMenuItemResponse>, BadRequest<string>> Handle(
        CreateMenuItemRequest request,
        ICommandHandler<CreateMenuItemCommand, Result<CreateMenuItemResponse>> handler,
        CancellationToken cancellationToken)
    {
        var command = new CreateMenuItemCommand(
            request.Title,
            request.Description,
            request.Price,
            CopyOrNull(request.Ingredients),
            CopyOrNull(request.Allergens));

        var result = handler.Handle(command, cancellationToken);
        return ResultHttpMapper.ToCreateMenuItemResult(result);
    }

    private static IReadOnlyList<string>? CopyOrNull(string[]? values) =>
        values is null ? null : Array.AsReadOnly(values.ToArray());
}
