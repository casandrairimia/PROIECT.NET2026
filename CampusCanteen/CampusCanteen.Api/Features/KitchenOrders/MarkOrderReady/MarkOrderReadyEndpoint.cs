using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.KitchenOrders.MarkOrderReady;

public static class MarkOrderReadyEndpoint
{
    public static void Map(RouteGroupBuilder group, string routeNamePrefix)
    {
        group.MapPatch("/{id:guid}/ready", Handle)
            .WithName($"{routeNamePrefix}MarkOrderReady")
            .WithSummary("Marks a placed order as ready for pickup");
    }

    private static async Task<Results<NoContent, NotFound, BadRequest<string>, Conflict<string>>> Handle(
        Guid id,
        ICommandHandler<MarkOrderReadyCommand, Result<bool>> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new MarkOrderReadyCommand(id), cancellationToken);
        return ResultHttpMapper.ToNoContentWithValidationAndConflictResult(result);
    }
}
