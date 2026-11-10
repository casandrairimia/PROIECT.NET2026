using System.Security.Claims;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.StudentProfiles.GetStudentProfile;

public static class GetStudentProfileEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("", HandleAsync).WithName("GetStudentProfile");

    private static async Task<Results<
        Results<Ok<StudentProfileResponse>, NotFound>,
        UnauthorizedHttpResult>> HandleAsync(
        ClaimsPrincipal user,
        IQueryHandler<GetStudentProfileQuery, Result<StudentProfileResponse>> handler,
        CancellationToken cancellationToken)
    {
        if (!StudentProfileEndpoints.TryGetStudentId(user, out var studentId))
            return TypedResults.Unauthorized();

        var result = await handler.HandleAsync(new GetStudentProfileQuery(studentId), cancellationToken);
        return ResultHttpMapper.ToGetByIdResult(result);
    }
}
