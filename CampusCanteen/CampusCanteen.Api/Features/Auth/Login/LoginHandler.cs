using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Features.Auth.Login;

public sealed class LoginHandler(
    IStudentAccountRepository accounts,
    IStudentLoginSecurity security,
    ILoginAttemptLockout loginAttemptLockout)
    : ICommandHandler<LoginCommand, Result<LoginResponse>>
{
    public async Task<Result<LoginResponse>> HandleAsync(
        LoginCommand command,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var email = command.Email?.Trim();
        var password = command.Password;
        if (string.IsNullOrEmpty(email) || email.Length > 254 ||
            string.IsNullOrEmpty(password) || password.Length > 128)
        {
            return Result<LoginResponse>.Failure(
                Error.Validation("Auth.InvalidLogin", "Introdu emailul și parola."));
        }

        var account = await accounts.FindByEmailAsync(email, cancellationToken);
        var normalizedEmail = email.ToUpperInvariant();
        var passwordIsValid = account is null
            ? security.VerifyUnknownAccountPassword(password)
            : security.VerifyPassword(account, password);

        var remainingLockout = loginAttemptLockout.GetRemainingLockout(normalizedEmail);
        if (remainingLockout is { } retryAfter)
        {
            return Result<LoginResponse>.Failure(Error.TooManyRequests(
                "Auth.LoginLocked",
                "Ai făcut prea multe încercări. Încearcă din nou după expirarea blocării.",
                Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds))));
        }

        if (account is null || !passwordIsValid)
        {
            loginAttemptLockout.RegisterFailure(normalizedEmail);
            return Result<LoginResponse>.Failure(
                Error.Unauthorized("Auth.LoginDenied", "Autentificarea a fost refuzată."));
        }

        loginAttemptLockout.RegisterSuccess(normalizedEmail);

        if (!account.IsEmailVerified)
        {
            return Result<LoginResponse>.Failure(
                Error.Forbidden("Auth.EmailNotVerified", "Confirmă adresa de email înainte de autentificare."));
        }

        return Result<LoginResponse>.Success(
            new LoginResponse(security.IssueAccessToken(account.Id, account.Role)));
    }
}
