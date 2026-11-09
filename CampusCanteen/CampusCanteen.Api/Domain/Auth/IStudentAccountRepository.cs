namespace CampusCanteen.Api.Domain.Auth;

public interface IStudentAccountRepository
{
    Task<StudentAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken);
    Task<StudentAccount?> FindForVerificationAsync(string email, CancellationToken cancellationToken);
    Task<bool> SaveVerificationAsync(CancellationToken cancellationToken);
}
