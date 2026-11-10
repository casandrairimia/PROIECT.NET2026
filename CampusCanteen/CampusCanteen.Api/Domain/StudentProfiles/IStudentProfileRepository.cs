using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Domain.StudentProfiles;

public interface IStudentProfileRepository
{
    Task<StudentProfile?> GetAsync(Guid studentId, CancellationToken cancellationToken = default);
    Task<StudentProfile?> GetForUpdateAsync(Guid studentId, CancellationToken cancellationToken = default);
    Task<Result<bool>> AddAsync(StudentProfile profile, CancellationToken cancellationToken = default);

    // Saves the entity loaded for update in the same scope.
    Task<Result<bool>> UpdateAsync(StudentProfile profile, CancellationToken cancellationToken = default);
}
