using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Common.Auth;
using Microsoft.AspNetCore.Http.HttpResults;
using System.Security.Claims;

namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenuById;

public static class GetDailyMenuByIdEndpoint
{
    public static void Map(RouteGroupBuilder group, string routeNamePrefix)
    {
        group.MapGet("/{id:guid}", Handle)
            .WithName($"{routeNamePrefix}GetDailyMenuById")
            .WithSummary("Gets a daily menu by ID");
    }

    private static async Task<Results<Ok<GetDailyMenuByIdResponse>, NotFound, BadRequest<string>>> Handle(
        Guid id,
        ClaimsPrincipal user,
        IQueryHandler<GetDailyMenuByIdQuery, Result<GetDailyMenuByIdResponse>> handler,
        CancellationToken cancellationToken)
    {
        var query = new GetDailyMenuByIdQuery(id, user.IsInRole(AuthPolicies.CanteenAdmin));
        var result = await handler.HandleAsync(query, cancellationToken);

        return ResultHttpMapper.ToOkWithValidationResult(result);
    }
}
