using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Domain.Common;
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
                Result<MenuItem> item = MenuItem.Create(
                    Guid.NewGuid(),
                    request.Title,
                    request.Description,
                    request.Price,
                    request.Ingredients,
                    request.Allergens
                );


                if (item.IsFailure)
                {
                    return TypedResults.BadRequest(item.Error.Message);
                }
                var checkedItem = item.Value;
                if (repository.Add(checkedItem).IsFailure)
                    return TypedResults.BadRequest(
                        "Produsul exista deja!");


                return TypedResults.Created(
                    $"/api/menu-items/{checkedItem.Id}",
                    new CreateMenuItemResponse(checkedItem.Id)
                );
            });
    }
}
