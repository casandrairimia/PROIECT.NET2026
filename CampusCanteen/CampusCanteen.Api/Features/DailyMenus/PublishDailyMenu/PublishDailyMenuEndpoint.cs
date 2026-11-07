using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;
namespace CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;


public static class PublishDailyMenuEndpoint
{
    public static void Map(RouteGroupBuilder group, string routeNamePrefix)
    {
        group.MapPost("/{id:guid}/publish", Handle)
            .WithName($"{routeNamePrefix}PublishDailyMenu")
            .WithSummary("Publishes a daily menu");
    }

    private static async Task<Results<Ok<PublishDailyMenuResponse>, NotFound, BadRequest<string>, Conflict<string>>> Handle(
        Guid Id,
        ICommandHandler<PublishDailyMenuCommand, Result<PublishDailyMenuResponse>> handler,
        CancellationToken cancellationToken)
    {
        var command = new PublishDailyMenuCommand(Id);
        var result = await handler.HandleAsync(command, cancellationToken);

        return ResultHttpMapper.ToOkWithValidationAndConflictResult(result);
    }
}