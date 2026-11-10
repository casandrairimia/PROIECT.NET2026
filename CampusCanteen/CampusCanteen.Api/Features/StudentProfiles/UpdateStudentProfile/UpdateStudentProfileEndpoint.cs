using System.Security.Claims;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.StudentProfiles.UpdateStudentProfile;

public static class UpdateStudentProfileEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("", HandleAsync).WithName("UpdateStudentProfile");

    private static async Task<Results<
        Results<Ok<StudentProfileResponse>, NotFound, BadRequest<string>, Conflict<string>>,
        UnauthorizedHttpResult>> HandleAsync(
        ClaimsPrincipal user,
        StudentProfileRequest request,
        ICommandHandler<UpdateStudentProfileCommand, Result<StudentProfileResponse>> handler,
        CancellationToken cancellationToken)
    {
        if (!StudentProfileEndpoints.TryGetStudentId(user, out var studentId))
            return TypedResults.Unauthorized();

        var result = await handler.HandleAsync(new UpdateStudentProfileCommand(studentId, request.ToData()), cancellationToken);
        return ResultHttpMapper.ToOkWithValidationAndConflictResult(result);
    }
}
