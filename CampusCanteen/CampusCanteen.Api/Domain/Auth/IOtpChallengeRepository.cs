namespace CampusCanteen.Api.Domain.Auth;

// Changes are persisted by IUnitOfWork, together with the account changes of the same request.
public interface IOtpChallengeRepository
{
    void Add(OtpChallenge challenge);
    Task<OtpChallenge?> GetForUpdateAsync(Guid id, CancellationToken cancellationToken);
}
