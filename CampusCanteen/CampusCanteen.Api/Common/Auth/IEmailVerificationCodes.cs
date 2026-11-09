using CampusCanteen.Api.Domain.Auth;

namespace CampusCanteen.Api.Common.Auth;

public interface IEmailVerificationCodes
{
    string Create(StudentAccount account);
    bool Matches(StudentAccount account, string code);
    bool CanDeliver { get; }
    Task<bool> SendAsync(string email, string code, CancellationToken cancellationToken);
}
