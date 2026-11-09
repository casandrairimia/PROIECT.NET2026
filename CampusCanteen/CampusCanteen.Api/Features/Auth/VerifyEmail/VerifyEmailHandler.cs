using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Features.Auth.VerifyEmail;

public sealed class VerifyEmailHandler(
    IStudentAccountRepository accounts,
    IEmailVerificationCodes codes,
    TimeProvider timeProvider) : ICommandHandler<VerifyEmailCommand, Result<bool>>
{
    public async Task<Result<bool>> HandleAsync(
        VerifyEmailCommand command, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var email = command.Email?.Trim();
        var code = command.Code;
        if (string.IsNullOrEmpty(email) || email.Length > 254 ||
            code is not { Length: 6 } || !code.All(char.IsAsciiDigit))
            return InvalidCode();

        var account = await accounts.FindForVerificationAsync(email, cancellationToken);
        var now = timeProvider.GetUtcNow();
        if (account is null || !account.CanVerifyEmail(now))
            return InvalidCode();

        var matches = codes.Matches(account, code);
        account.RecordEmailVerificationAttempt(matches, now);
        var saved = await accounts.SaveVerificationAsync(cancellationToken);

        return saved && matches ? Result<bool>.Success(true) : InvalidCode();
    }

    private static Result<bool> InvalidCode() => Result<bool>.Failure(
        Error.Validation("Auth.InvalidVerificationCode", "Codul de verificare este invalid sau expirat."));
}
