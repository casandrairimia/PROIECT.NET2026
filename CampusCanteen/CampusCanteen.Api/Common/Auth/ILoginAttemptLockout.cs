namespace CampusCanteen.Api.Common.Auth;

public interface ILoginAttemptLockout
{
    TimeSpan? GetRemainingLockout(string normalizedEmail);
    void RegisterFailure(string normalizedEmail);
    void RegisterSuccess(string normalizedEmail);
}
