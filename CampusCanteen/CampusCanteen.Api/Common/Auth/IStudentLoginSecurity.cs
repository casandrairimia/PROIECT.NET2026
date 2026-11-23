using CampusCanteen.Api.Domain.Auth;

namespace CampusCanteen.Api.Common.Auth;

public interface IStudentLoginSecurity
{
    bool VerifyPassword(StudentAccount account, string password);
    string IssueAccessToken(Guid studentId, UserRole role = UserRole.Student);
} 