using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Reviews.GetMenuItemReviews;

public static class GetMenuItemReviewsEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapGet("/{id:guid}/reviews", Handle)
            .WithName("V1GetMenuItemReviews")
            .WithSummary("Gets the average rating and the newest reviews of a dish");
    }

    private static async Task<Results<Ok<GetMenuItemReviewsResponse>, NotFound, BadRequest<string>>> Handle(
        Guid id,
        IQueryHandler<GetMenuItemReviewsQuery, Result<GetMenuItemReviewsResponse>> handler,
        CancellationToken cancellationToken,
        int page = 1,
        int pageSize = 10)
    {
        var result = await handler.HandleAsync(new GetMenuItemReviewsQuery(id, page, pageSize), cancellationToken);

        return ResultHttpMapper.ToOkWithValidationResult(result);
    }
}
