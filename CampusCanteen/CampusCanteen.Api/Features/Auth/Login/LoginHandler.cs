using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Features.Auth.Login;

public sealed class LoginHandler(
    IStudentAccountRepository accounts,
    IStudentLoginSecurity security,
    OtpChallengeIssuer otpIssuer)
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
        if (account is null || !security.VerifyPassword(account, password))
        {
            return Result<LoginResponse>.Failure(
                Error.Unauthorized("Auth.LoginDenied", "Autentificarea a fost refuzată."));
        }

        if (!account.IsEmailVerified)
        {
            return Result<LoginResponse>.Failure(
                Error.Forbidden("Auth.EmailNotVerified", "Confirmă adresa de email înainte de autentificare."));
        }

        var challenge = await otpIssuer.IssueAsync(account, OtpPurpose.Login, cancellationToken);
        return challenge.IsFailure
            ? Result<LoginResponse>.Failure(challenge.Error)
            : Result<LoginResponse>.Success(new LoginResponse(challenge.Value.Id, challenge.Value.ExpiresAt));
    }
}
