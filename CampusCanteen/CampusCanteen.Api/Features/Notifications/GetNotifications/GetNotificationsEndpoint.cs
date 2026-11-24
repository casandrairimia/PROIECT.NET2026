using System.Security.Claims;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Notifications.GetNotifications;

public static class GetNotificationsEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("", HandleAsync).WithName("GetStudentNotifications");

    private static async Task<Results<Ok<GetNotificationsResponse>, BadRequest<string>>> HandleAsync(
        ClaimsPrincipal user, IQueryHandler<GetNotificationsQuery, Result<GetNotificationsResponse>> handler,
        CancellationToken cancellationToken, int page = 1, int pageSize = 20)
    {
        var result = await handler.HandleAsync(new GetNotificationsQuery(
            StudentIdentity.GetStudentId(user), page, pageSize), cancellationToken);
        return ResultHttpMapper.ToValidatedOkResult(result);
    }
}
