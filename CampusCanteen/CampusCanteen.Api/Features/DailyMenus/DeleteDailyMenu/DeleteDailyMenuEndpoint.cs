using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Common.Results;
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

    private static Results<NoContent, NotFound<DeleteDailyMenuResponse>> Handle(
        [AsParameters] DeleteDailyMenuRequest request,
        ICommandHandler<DeleteDailyMenuCommand, Result<bool>> handler,
        CancellationToken cancellationToken)
    {
        var command = new DeleteDailyMenuCommand(request.Id);
        var result = handler.Handle(command, cancellationToken);
        return ResultHttpMapper.ToDeleteDailyMenuResult(result);
    }
}
