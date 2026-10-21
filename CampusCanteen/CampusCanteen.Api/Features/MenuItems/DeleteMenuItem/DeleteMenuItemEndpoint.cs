using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;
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
        IMenuItemRepository repository,
        IDailyMenuRepository dailyMenuRepository)
    {
        if (repository.GetById(request.Id) is null)
            return TypedResults.NotFound(new DeleteMenuItemResponse("Menu item not found."));

        try
        {
            MenuItemDeletionPolicy.EnsureCanDelete(request.Id, dailyMenuRepository.GetAll());
        }
        catch (InvalidOperationException ex)
        {
            return TypedResults.BadRequest(new DeleteMenuItemResponse(ex.Message));
        }

        return repository.Delete(request.Id)
            ? TypedResults.NoContent()
            : TypedResults.NotFound(new DeleteMenuItemResponse("Menu item not found."));
    }
}
