using CampusCanteen.Api.Domain.MenuItems;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.MenuItems.GetMenuItemById;

public static class GetMenuItemById
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/{id:guid}",
           async Task <Results<Ok<GetMenuItemByIdResponse>, NotFound>> (
                Guid id,
                IMenuItemRepository repository,
                CancellationToken cancellationToken) =>
            {
                var item = await repository.GetByIdAsync(id, cancellationToken);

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