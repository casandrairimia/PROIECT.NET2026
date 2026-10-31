using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.KitchenOrders.MarkOrderNoShow;

public static class MarkOrderNoShowEndpoint
{
    public static void Map(RouteGroupBuilder group, string routeNamePrefix)
    {
        group.MapPatch("/{id:guid}/no-show", Handle)
            .WithName($"{routeNamePrefix}MarkOrderNoShow")
            .WithSummary("Marks a placed order as no-show after its pickup window ends");
    }

    private static async Task<Results<NoContent, NotFound, BadRequest<string>, Conflict<string>>> Handle(
        Guid id,
        ICommandHandler<MarkOrderNoShowCommand, Result<bool>> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new MarkOrderNoShowCommand(id), cancellationToken);
        return ResultHttpMapper.ToNoContentWithValidationAndConflictResult(result);
    }
}
