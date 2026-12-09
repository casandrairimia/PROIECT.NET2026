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

    private static string Body(string code, OtpPurpose purpose)
    {
        var lifetime = OtpChallenge.LifetimeFor(purpose).TotalMinutes;
        var instructions = purpose switch
        {
            OtpPurpose.Login =>
                "Introdu codul în ecranul de autentificare pentru a continua. Codul poate fi folosit o singură dată.",
            OtpPurpose.PasswordChange =>
                "Introdu codul în formularul de resetare a parolei. Parola se schimbă numai după ce finalizezi procesul.",
            _ =>
                "Introdu codul în formularul de confirmare a adresei de email. Confirmarea ne ajută să ne asigurăm că adresa îți aparține."
        };
        var safety = purpose == OtpPurpose.PasswordChange
            ? "Dacă nu tu ai cerut resetarea parolei, ignoră acest mesaj; parola ta rămâne neschimbată. Nu transmite codul nimănui."
            : "Dacă nu tu ai cerut acest cod, ignoră mesajul și nu îl transmite nimănui.";

        return $"""
            Bună!

            {instructions}

            Codul tău CampusCanteen
            {code}

            Codul este valabil {lifetime:0} minute și poate fi folosit o singură dată. Dacă expiră, solicită un cod nou din aplicație.

            {safety}

            Echipa CampusCanteen
            """;
    }
}
