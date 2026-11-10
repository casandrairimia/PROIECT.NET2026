using CampusCanteen.Api.Domain.StudentProfiles;

namespace CampusCanteen.Api.Features.StudentProfiles.CreateStudentProfile;

public sealed record CreateStudentProfileCommand(Guid StudentId, StudentProfileData Data);
