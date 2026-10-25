using CampusCanteen.Api.Domain.DailyMenus;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.DailyMenus.DeleteDailyMenu;

public static class DeleteDailyMenuEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapDelete("/{id:guid}", Handle)
            .WithName("DeleteDailyMenu")
            .WithSummary("Deletes a daily menu and its owned entries");
    }

    private static async Task<Results<NoContent, NotFound<DeleteDailyMenuResponse>>> Handle(
        [AsParameters] DeleteDailyMenuRequest request,
        IDailyMenuRepository repository,
        CancellationToken cancellationToken)
    {
        return (await repository.DeleteAsync(request.Id, cancellationToken)).IsSuccess
            ? TypedResults.NoContent()
            : TypedResults.NotFound(new DeleteDailyMenuResponse("Daily menu not found."));
    }
}
