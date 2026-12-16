using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Common.Auth;
using Microsoft.AspNetCore.Http.HttpResults;
using System.Security.Claims;

namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;

public static class GetDailyMenusEndpoint
{
    public static void Map(RouteGroupBuilder group, string routeNamePrefix)
    {
        group.MapGet("/", Handle)
            .WithName($"{routeNamePrefix}GetDailyMenus")
            .WithSummary("Gets all daily menus");
    }

    private static async Task<Ok<IReadOnlyList<GetDailyMenusResponse>>> Handle(
        ClaimsPrincipal user,
        IQueryHandler<GetDailyMenusQuery, Result<GetDailyMenusListResponse>> handler,
        CancellationToken cancellationToken)
    {
        var query = new GetDailyMenusQuery(user.IsInRole(AuthPolicies.CanteenAdmin));
        var result = await handler.HandleAsync(query, cancellationToken);

        return ResultHttpMapper.ToOkResult(result, response => response.Items);
    }
}
