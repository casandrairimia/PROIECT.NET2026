using CampusCanteen.Api.Domain.MenuItems;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.MenuItems.GetMenuItemById;

public static class GetMenuItemById
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/{id:guid}",
            Results<Ok<GetMenuItemByIdResponse>, NotFound> (
                Guid id,
                IMenuItemRepository repository) =>
            {
                var item = repository.GetById(id);

                if (item is null)
                {
                    return TypedResults.NotFound();
                }

                return TypedResults.Ok(
                    new GetMenuItemByIdResponse(
                        item.Id,
                        item.Title,
                        item.Description,
                        item.Price,
                        item.Ingredients,
                        item.Allergens
                    )
                );
            });
    }
}