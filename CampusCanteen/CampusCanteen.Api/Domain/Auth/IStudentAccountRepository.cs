using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Domain.Auth;

public interface IStudentAccountRepository
{
    Task<Result<bool>> AddAsync(StudentAccount account, CancellationToken cancellationToken);
    Task<string?> FindEmailByIdAsync(Guid studentId, CancellationToken cancellationToken);
    Task<StudentAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken);
    Task<StudentAccount?> FindByIdForUpdateAsync(Guid id, CancellationToken cancellationToken);
}
