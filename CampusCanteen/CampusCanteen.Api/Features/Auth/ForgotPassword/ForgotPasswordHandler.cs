using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Features.Auth.ForgotPassword;

public sealed class ForgotPasswordHandler(
    IStudentAccountRepository accounts,
    OtpChallengeIssuer otpIssuer,
    TimeProvider timeProvider)
    : ICommandHandler<ForgotPasswordCommand, Result<ForgotPasswordResponse>>
{
    public async Task<Result<ForgotPasswordResponse>> HandleAsync(
        ForgotPasswordCommand command,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var email = command.Email?.Trim();
        if (string.IsNullOrEmpty(email) || email.Length > 254)
        {
            return Result<ForgotPasswordResponse>.Failure(
                Error.Validation("Auth.InvalidEmail", "Introdu o adresă de email validă."));
        }

        // An unknown or unverified email gets the same response without an email, so the
        // endpoint does not reveal which addresses have an account.
        var account = await accounts.FindByEmailAsync(email, cancellationToken);
        if (account is null || !account.IsEmailVerified)
        {
            return Result<ForgotPasswordResponse>.Success(new ForgotPasswordResponse(
                Guid.NewGuid(),
                timeProvider.GetUtcNow() + OtpChallenge.LifetimeFor(OtpPurpose.PasswordChange)));
        }

        var challenge = await otpIssuer.IssueAsync(account, OtpPurpose.PasswordChange, cancellationToken);
        return challenge.IsFailure
            ? Result<ForgotPasswordResponse>.Failure(challenge.Error)
            : Result<ForgotPasswordResponse>.Success(
                new ForgotPasswordResponse(challenge.Value.Id, challenge.Value.ExpiresAt));
    }
}
