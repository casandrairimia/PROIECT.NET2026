using System.Security.Claims;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Reviews.CreateReview;

public static class CreateReviewEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapPost("/{id:guid}/reviews", Handle)
            .RequireStudent()
            .WithName("V1CreateMenuItemReview")
            .WithSummary("Reviews a dish the authenticated student has picked up");
    }

    private static async Task<Results<Created<CreateReviewResponse>, BadRequest<string>, NotFound<string>, Conflict<string>>> Handle(
        Guid id,
        CreateReviewRequest request,
        ClaimsPrincipal user,
        ICommandHandler<CreateReviewCommand, Result<CreateReviewResponse>> handler,
        CancellationToken cancellationToken)
    {
        var command = new CreateReviewCommand(
            StudentIdentity.GetStudentId(user), id, request.Rating, request.Comment);
        var result = await handler.HandleAsync(command, cancellationToken);

        // Reviews have no individual route, so Location points to the dish's review list.
        return ResultHttpMapper.ToCreateWithNotFoundResult(result, $"/api/v1/menu-items/{id}/reviews");
    }
}
