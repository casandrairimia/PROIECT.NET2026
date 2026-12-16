using CampusCanteen.Api.Domain.Auth;

namespace CampusCanteen.Api.Common.Auth;

public interface IStudentLoginSecurity
{
    bool VerifyPassword(StudentAccount account, string password);
    bool VerifyUnknownAccountPassword(string password);
    string IssueAccessToken(Guid studentId, UserRole role = UserRole.Student);
    string HashOtp(string code);
    bool VerifyOtp(string codeHash, string code);
}
