using CampusCanteen.Api.Domain.MenuItems;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.MenuItems.CreateMenuItem;

public static class CreateMenuItem
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/",
            Results<Created<CreateMenuItemResponse>, BadRequest<string>> (
                CreateMenuItemRequest request,
                IMenuItemRepository repository) =>
            {
                try
                {
                    var item = new MenuItem(
                        Guid.NewGuid(),
                        request.Title,
                        request.Description,
                        request.Price,
                        request.Ingredients,
                        request.Allergens
                    );

                    if (!repository.Add(item))
                        return TypedResults.BadRequest(
                            "Produsul exista deja!");

                    return TypedResults.Created(
                        $"/api/menu-items/{item.Id}",
                        new CreateMenuItemResponse(item.Id)
                    );
                }
                catch (ArgumentException ex)
                {
                    return TypedResults.BadRequest(ex.Message);
                }
            });
    }
}