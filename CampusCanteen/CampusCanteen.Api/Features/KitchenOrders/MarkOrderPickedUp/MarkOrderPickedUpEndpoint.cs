using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.KitchenOrders.MarkOrderPickedUp;

public static class MarkOrderPickedUpEndpoint
{
    public static void Map(RouteGroupBuilder group, string routeNamePrefix)
    {
        group.MapPatch("/{id:guid}/picked-up", Handle)
            .WithName($"{routeNamePrefix}MarkOrderPickedUp")
            .WithSummary("Marks a placed order as picked up");
    }

    private static async Task<Results<NoContent, NotFound, BadRequest<string>, Conflict<string>>> Handle(
        Guid id,
        ICommandHandler<MarkOrderPickedUpCommand, Result<bool>> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new MarkOrderPickedUpCommand(id), cancellationToken);
        return ResultHttpMapper.ToNoContentWithValidationAndConflictResult(result);
    }
}
