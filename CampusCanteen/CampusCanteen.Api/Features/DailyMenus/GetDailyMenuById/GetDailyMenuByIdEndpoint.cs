using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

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
        IQueryHandler<GetDailyMenuByIdQuery, Result<GetDailyMenuByIdResponse>> handler,
        CancellationToken cancellationToken)
    {
        var query = new GetDailyMenuByIdQuery(id);
        var result = await handler.HandleAsync(query, cancellationToken);

        return ResultHttpMapper.ToGetDailyMenuByIdResult(result);
    }
}
