using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.DailyMenus.DeleteDailyMenu;

public static class DeleteDailyMenuEndpoint
{
    public static void Map(RouteGroupBuilder group, string routeNamePrefix)
    {
        group.MapDelete("/{id:guid}", Handle)
            .WithName($"{routeNamePrefix}DeleteDailyMenu")
            .WithSummary("Deletes a daily menu");
    }

    private static async Task<Results<NoContent, NotFound<DeleteDailyMenuResponse>, BadRequest<DeleteDailyMenuResponse>>> Handle(
        Guid id,
        ICommandHandler<DeleteDailyMenuCommand, Result<bool>> handler,
        CancellationToken cancellationToken)
    {
        var command = new DeleteDailyMenuCommand(id);
        var result = await handler.HandleAsync(command, cancellationToken);

        return ResultHttpMapper.ToDeleteResult(result, msg => new DeleteDailyMenuResponse(msg));
    }
}
