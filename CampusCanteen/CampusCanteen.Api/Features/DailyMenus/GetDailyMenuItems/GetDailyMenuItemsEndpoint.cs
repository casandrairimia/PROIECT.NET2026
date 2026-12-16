using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using CampusCanteen.Api.Common.Auth;
using System.Security.Claims;

namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenuItems;

public static class GetDailyMenuItemsEndpoint
{
    public static void Map(RouteGroupBuilder group, string routeNamePrefix)
    {
        group.MapGet("/{id:guid}/items", Handle)
            .WithName($"{routeNamePrefix}GetDailyMenuItems")
            .WithSummary("Gets a paginated, searchable catalog for a daily menu");
    }

    private static async Task<Results<Ok<GetDailyMenuItemsResponse>, NotFound, BadRequest<string>>> Handle(
        Guid id,
        ClaimsPrincipal user,
        IQueryHandler<GetDailyMenuItemsQuery, Result<GetDailyMenuItemsResponse>> handler,
        CancellationToken cancellationToken,
        int? page = null,
        int? pageSize = null,
        string? search = null,
        bool availableOnly = false,
        string[]? excludeAllergen = null)
    {
        var query = new GetDailyMenuItemsQuery(
            id,
            user.IsInRole(AuthPolicies.CanteenAdmin),
            page ?? 1,
            pageSize ?? 20,
            search,
            availableOnly,
            excludeAllergen);
        var result = await handler.HandleAsync(query, cancellationToken);
        return ResultHttpMapper.ToOkWithValidationResult(result);
    }
}
