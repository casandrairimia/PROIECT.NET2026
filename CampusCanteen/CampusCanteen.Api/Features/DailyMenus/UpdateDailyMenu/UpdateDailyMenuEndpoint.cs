using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;

public static class UpdateDailyMenuEndpoint
{
    public static void Map(RouteGroupBuilder group, string routeNamePrefix)
    {
        group.MapPut("/{id:guid}", Handle)
            .WithName($"{routeNamePrefix}UpdateDailyMenu")
            .WithSummary("Updates a daily menu");
    }

    public static async Task<Results<Ok<UpdateDailyMenuResponse>, NotFound, ValidationProblem, Conflict<string>>> Handle(
        Guid id,
        UpdateDailyMenuRequest request,
        ICommandHandler<UpdateDailyMenuCommand, Result<UpdateDailyMenuResponse>> handler,
        CancellationToken cancellationToken)
    {
        var entries = request.Entries?.Select(e => e is null 
            ? null 
            : new UpdateDailyMenuEntryCommand(e.MenuItemId, e.InitialStock))
            .ToArray();

        var command = new UpdateDailyMenuCommand(
            id, 
            request.Date, 
            request.OrderCutoff, 
            entries is not null ? Array.AsReadOnly(entries) : null);

        var result = await handler.HandleAsync(command, cancellationToken);

        return ResultHttpMapper.ToUpdateDailyMenuResult(result);
    }
}
