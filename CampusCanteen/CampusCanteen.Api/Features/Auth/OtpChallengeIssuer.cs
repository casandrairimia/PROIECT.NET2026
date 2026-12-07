using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Features.Auth;

// Shared by register, login and resend: stores a new code (hash only) and emails it.
public sealed class OtpChallengeIssuer(
    IOtpGenerator generator,
    IStudentLoginSecurity security,
    IOtpChallengeRepository challenges,
    IUnitOfWork unitOfWork,
    IEmailSender emailSender,
    TimeProvider timeProvider)
{
    public async Task<Result<OtpChallenge>> IssueAsync(
        StudentAccount account,
        OtpPurpose purpose,
        CancellationToken cancellationToken,
        OtpChallenge? replaces = null)
    {
        var now = timeProvider.GetUtcNow();
        var code = generator.Generate();
        var challenge = OtpChallenge.Create(account.Id, purpose, security.HashOtp(code), now);
        replaces?.Revoke(now);
        challenges.Add(challenge);

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        if (saved.IsFailure)
            return Result<OtpChallenge>.Failure(saved.Error);

        await emailSender.SendAsync(account.Email, Subject(purpose), Body(code, purpose), cancellationToken);
        return Result<OtpChallenge>.Success(challenge);
    }

    private static string Subject(OtpPurpose purpose) => purpose switch
    {
        OtpPurpose.Login => "Codul tău de autentificare CampusCanteen",
        OtpPurpose.PasswordChange => "Resetarea parolei CampusCanteen",
        _ => "Confirmă adresa de email pentru CampusCanteen"
    };

    private static string Body(string code, OtpPurpose purpose) =>
        $"Codul tău este {code}. Este valabil {OtpChallenge.LifetimeFor(purpose).TotalMinutes:0} minute. " +
        (purpose == OtpPurpose.PasswordChange
            ? "Dacă nu tu ai cerut resetarea parolei, ignoră mesajul; parola ta rămâne neschimbată."
            : "Dacă nu tu ai cerut acest cod, ignoră mesajul.");
}
