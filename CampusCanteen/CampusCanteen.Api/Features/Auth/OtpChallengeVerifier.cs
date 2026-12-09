using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Features.Auth;

// Shared by verify-email and password reset. A failed attempt is saved here; on success the
// challenge is consumed in memory and the caller adds its own changes before saving once.
public sealed class OtpChallengeVerifier(
    IOtpChallengeRepository challenges,
    IStudentAccountRepository accounts,
    IStudentLoginSecurity security,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    private static readonly Error InvalidChallenge =
        Error.Unauthorized("Otp.InvalidChallenge", "Codul nu este valid. Cere un cod nou.");

    public async Task<Result<StudentAccount>> VerifyAsync(
        Guid? challengeId,
        string? code,
        OtpPurpose purpose,
        CancellationToken cancellationToken)
    {
        if (challengeId is not { } id || id == Guid.Empty || !IsSixDigitCode(code))
        {
            return Result<StudentAccount>.Failure(
                Error.Validation("Otp.InvalidInput", "Introdu codul de 6 cifre primit pe email."));
        }

        var challenge = await challenges.GetForUpdateAsync(id, cancellationToken);
        if (challenge is null || challenge.Purpose != purpose)
            return Result<StudentAccount>.Failure(InvalidChallenge);

        var account = await accounts.FindByIdForUpdateAsync(challenge.AccountId, cancellationToken);
        if (account is null)
            return Result<StudentAccount>.Failure(InvalidChallenge);

        var verified = challenge.Verify(security.VerifyOtp(challenge.CodeHash, code!), timeProvider.GetUtcNow());
        if (verified.IsFailure)
        {
            var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<StudentAccount>.Failure(saved.IsFailure ? saved.Error : verified.Error);
        }

        return Result<StudentAccount>.Success(account);
    }

    private static bool IsSixDigitCode(string? code) =>
        code is { Length: 6 } && code.All(char.IsAsciiDigit);
}
