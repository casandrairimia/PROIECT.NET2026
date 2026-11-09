using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Features.Auth.ResendVerification;

public sealed class ResendVerificationHandler(
    IStudentAccountRepository accounts,
    IStudentLoginSecurity security,
    IEmailVerificationCodes codes,
    TimeProvider timeProvider) : ICommandHandler<ResendVerificationCommand, Result<bool>>
{
    public async Task<Result<bool>> HandleAsync(
        ResendVerificationCommand command, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var email = command.Email?.Trim();
        var password = command.Password;
        if (string.IsNullOrEmpty(email) || email.Length > 254 ||
            string.IsNullOrEmpty(password) || password.Length > 128)
            return InvalidCredentials();

        var account = await accounts.FindForVerificationAsync(email, cancellationToken);
        if (account is null || !security.VerifyPassword(account, password))
            return InvalidCredentials();

        if (account.EmailVerifiedAt is not null)
            return Result<bool>.Failure(
                Error.Conflict("Auth.EmailAlreadyVerified", "Adresa este deja verificată."));

        if (account.EmailVerificationExpiresAt > timeProvider.GetUtcNow().AddMinutes(9))
            return Result<bool>.Failure(
                Error.Conflict("Auth.VerificationCooldown", "Așteaptă un minut înainte de a cere alt cod."));

        if (!codes.CanDeliver)
            return DeliveryUnavailable();

        var code = codes.Create(account);
        if (!await accounts.SaveVerificationAsync(cancellationToken))
            return Result<bool>.Failure(
                Error.Conflict("Auth.VerificationChanged", "Starea codului s-a schimbat. Încearcă din nou."));

        return await codes.SendAsync(account.Email, code, cancellationToken)
            ? Result<bool>.Success(true)
            : DeliveryUnavailable();
    }

    private static Result<bool> InvalidCredentials() => Result<bool>.Failure(
        Error.Unauthorized("Auth.LoginDenied", "Autentificarea a fost refuzată."));

    private static Result<bool> DeliveryUnavailable() => Result<bool>.Failure(
        Error.Unavailable("Auth.EmailDeliveryUnavailable", "Trimiterea codului este indisponibilă."));
}
