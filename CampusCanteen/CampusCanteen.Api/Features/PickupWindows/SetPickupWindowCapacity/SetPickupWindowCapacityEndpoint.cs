using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.PickupWindows.SetPickupWindowCapacity;

public static class SetPickupWindowCapacityEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapPut("/capacity", Handle)
            .WithName("SetPickupWindowCapacity")
            .WithSummary("Creates a pickup window or changes its capacity");
    }

    private static async Task<Results<Ok<SetPickupWindowCapacityResponse>, NotFound, BadRequest<string>, Conflict<string>>> Handle(
        SetPickupWindowCapacityRequest request,
        ICommandHandler<SetPickupWindowCapacityCommand, Result<SetPickupWindowCapacityResponse>> handler,
        CancellationToken cancellationToken)
    {
        var command = new SetPickupWindowCapacityCommand(request.StartsAt, request.EndsAt, request.Capacity);
        var result = await handler.HandleAsync(command, cancellationToken);

        return ResultHttpMapper.ToOkWithValidationAndConflictResult(result);
    }
}
