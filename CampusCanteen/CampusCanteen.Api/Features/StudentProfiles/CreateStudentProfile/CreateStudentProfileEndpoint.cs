using System.Security.Claims;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.StudentProfiles.CreateStudentProfile;

public static class CreateStudentProfileEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("", HandleAsync).WithName("CreateStudentProfile");

    private static async Task<Results<
        Results<Created<StudentProfileResponse>, BadRequest<string>, NotFound<string>, Conflict<string>>,
        UnauthorizedHttpResult>> HandleAsync(
        ClaimsPrincipal user,
        StudentProfileRequest request,
        ICommandHandler<CreateStudentProfileCommand, Result<StudentProfileResponse>> handler,
        CancellationToken cancellationToken)
    {
        if (!StudentProfileEndpoints.TryGetStudentId(user, out var studentId))
            return TypedResults.Unauthorized();

        var result = await handler.HandleAsync(new CreateStudentProfileCommand(studentId, request.ToData()), cancellationToken);
        return ResultHttpMapper.ToCreateWithNotFoundResult(result, StudentProfileEndpoints.Path);
    }
}
