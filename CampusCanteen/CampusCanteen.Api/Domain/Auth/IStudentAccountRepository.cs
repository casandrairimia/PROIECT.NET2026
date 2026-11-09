namespace CampusCanteen.Api.Domain.Auth;

public interface IStudentAccountRepository
{
    Task<StudentAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken);
}
