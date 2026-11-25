using System.Security.Claims;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Notifications.MarkNotificationRead;

public static class MarkNotificationReadEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPatch("/{id:guid}/read", HandleAsync).WithName("MarkStudentNotificationRead");

    private static async Task<Results<NoContent, NotFound, BadRequest<string>>> HandleAsync(
        Guid id, ClaimsPrincipal user, ICommandHandler<MarkNotificationReadCommand, Result<bool>> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new MarkNotificationReadCommand(
            StudentIdentity.GetStudentId(user), id), cancellationToken);
        return ResultHttpMapper.ToValidatedNoContentResult(result);
    }
}
