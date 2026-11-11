using System.Security.Claims;
using CampusCanteen.Api.Features.StudentProfiles.CreateStudentProfile;
using CampusCanteen.Api.Features.StudentProfiles.GetStudentProfile;
using CampusCanteen.Api.Features.StudentProfiles.UpdateStudentProfile;

namespace CampusCanteen.Api.Features.StudentProfiles;

public static class StudentProfileEndpoints
{
    internal const string Path = "/api/v1/student/profile";

    public static void MapStudentProfileEndpoints(this WebApplication app)
    {
        var group = app.MapGroup(Path).WithTags("Student profile").RequireAuthorization();
        CreateStudentProfileEndpoint.Map(group);
        GetStudentProfileEndpoint.Map(group);
        UpdateStudentProfileEndpoint.Map(group);
    }

    internal static bool TryGetStudentId(ClaimsPrincipal user, out Guid studentId)
    {
        studentId = Guid.Empty;
        return user.Identity is ClaimsIdentity { IsAuthenticated: true } identity
            && Guid.TryParse(identity.FindFirst("sub")?.Value, out studentId)
            && studentId != Guid.Empty;
    }
}
