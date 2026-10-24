using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Common.Results;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenuById;

public static class GetDailyMenuByIdEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapGet("/{id:guid}", Handle).WithName("GetDailyMenuById").WithSummary("Gets a daily menu by ID");
    }

    private static Results<Ok<GetDailyMenuByIdResponse>, BadRequest<string>, NotFound> Handle(
        [AsParameters] GetDailyMenuByIdRequest request,
        IQueryHandler<GetDailyMenuByIdQuery, Result<GetDailyMenuByIdResponse>> handler,
        CancellationToken cancellationToken)
    {
        var query = new GetDailyMenuByIdQuery(request.Id);
        var result = handler.Handle(query, cancellationToken);
        return ResultHttpMapper.ToGetDailyMenuByIdResult(result);
    }
}
