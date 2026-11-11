using CampusCanteen.Api.Domain.StudentProfiles;

namespace CampusCanteen.Api.Features.StudentProfiles.UpdateStudentProfile;

public sealed record UpdateStudentProfileCommand(Guid StudentId, StudentProfileData Data);
