using System.Security.Claims;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Reviews.GetMyReviews;

public static class GetMyReviewsEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapGet("/mine", Handle)
            .RequireStudent()
            .WithName("V1GetMyReviews")
            .WithSummary("Gets the reviews written by the authenticated student");
    }

    private static async Task<Ok<GetMyReviewsResponse>> Handle(
        ClaimsPrincipal user,
        IQueryHandler<GetMyReviewsQuery, Result<GetMyReviewsResponse>> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new GetMyReviewsQuery(StudentIdentity.GetStudentId(user)), cancellationToken);

        return ResultHttpMapper.ToOkResult(result, response => response);
    }
}
