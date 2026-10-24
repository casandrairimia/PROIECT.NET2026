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

    private static IResult Handle(
        Guid id,
        UpdateMenuItemRequest request,
        IMenuItemRepository repository)
    {
        var item = repository.GetById(id);
        if (item is null)
        {
            return TypedResults.NotFound();
        }

        var result = item.UpdateDetails(request.Name, request.Description, request.Price);
        if (result.IsFailure)
        {
            return TypedResults.BadRequest(result.Error.Message);
        }

        if (repository.Update(item).IsFailure)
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
