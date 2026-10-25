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

    private static async Task<Results<NoContent, NotFound<DeleteMenuItemResponse>, BadRequest<DeleteMenuItemResponse>>> Handle(
        [AsParameters] DeleteMenuItemRequest request,
        IMenuItemRepository repository,
        IDailyMenuRepository dailyMenuRepository,
        CancellationToken cancellationToken)
    {
        if (await repository.GetByIdAsync(request.Id, cancellationToken) is null)
            return TypedResults.NotFound(new DeleteMenuItemResponse("Menu item not found."));

        var result = MenuItemDeletionPolicy.EnsureCanDelete(request.Id, await dailyMenuRepository.GetAllAsync(cancellationToken));
        if (result.IsFailure)
        {
            return TypedResults.BadRequest(new DeleteMenuItemResponse(result.Error.Message));
        }

        return (await repository.DeleteAsync(request.Id, cancellationToken)).IsSuccess
            ? TypedResults.NoContent()
            : TypedResults.NotFound(new DeleteMenuItemResponse("Menu item not found."));
    }
}
