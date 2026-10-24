using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Common.Results;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;

public static class UpdateDailyMenuEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapPut("/{id:guid}", Handle).WithName("UpdateDailyMenu").WithSummary("Updates a daily menu");
    }

    private static Results<Ok<UpdateDailyMenuResponse>, NotFound, ValidationProblem> Handle(
        Guid id,
        UpdateDailyMenuRequest request,
        ICommandHandler<UpdateDailyMenuCommand, Result<UpdateDailyMenuResponse>> handler,
        CancellationToken cancellationToken)
    {
        var command = new UpdateDailyMenuCommand(
            id,
            request.Date,
            request.OrderCutoff,
            request.Entries?
                .Select(e => new UpdateDailyMenuEntryCommand(e.MenuItemId, e.InitialStock))
                .ToArray());

        var result = handler.Handle(command, cancellationToken);
        return ResultHttpMapper.ToUpdateDailyMenuResult(result);
    }
}
