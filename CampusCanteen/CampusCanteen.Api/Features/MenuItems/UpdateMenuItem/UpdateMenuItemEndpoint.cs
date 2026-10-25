using CampusCanteen.Api.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;

public static class UpdateMenuItemEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapPut("/{id:guid}", Handle)
            .WithName("UpdateMenuItem")
            .WithSummary("Updates a menu item");
    }

    private static async Task <IResult> Handle(
        Guid id,
        UpdateMenuItemRequest request,
        IMenuItemRepository repository,
        CancellationToken cancellationToken)
    {
        var item = await repository.GetByIdAsync(id, cancellationToken);
        if (item is null)
        {
            return TypedResults.NotFound();
        }

        var result = item.UpdateDetails(request.Name, request.Description, request.Price);
        if (result.IsFailure)
        {
            return TypedResults.BadRequest(result.Error.Message);
        }

        if ((await repository.UpdateAsync(item, cancellationToken)).IsFailure)
        {
            return TypedResults.NotFound();
        }

        var response = new UpdateMenuItemResponse(
            item.Id,
            item.Name,
            item.Description,
            item.Price
        );

        return TypedResults.Ok(response);
    }
}
