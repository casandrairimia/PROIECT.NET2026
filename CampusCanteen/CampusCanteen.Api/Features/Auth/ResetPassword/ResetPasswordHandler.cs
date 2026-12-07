using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Identity;

namespace CampusCanteen.Api.Features.Auth.ResetPassword;

public sealed class ResetPasswordHandler(
    OtpChallengeVerifier verifier,
    IPasswordHasher<string> passwordHasher,
    IUnitOfWork unitOfWork)
    : ICommandHandler<ResetPasswordCommand, Result<bool>>
{
    public async Task<Result<bool>> HandleAsync(
        ResetPasswordCommand command,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var passwordValid = PasswordPolicy.Validate(command.NewPassword);
        if (passwordValid.IsFailure)
            return passwordValid;

        var verified = await verifier.VerifyAsync(
            command.ChallengeId, command.Code, OtpPurpose.PasswordChange, cancellationToken);
        if (verified.IsFailure)
            return Result<bool>.Failure(verified.Error);

        var account = verified.Value;
        account.ChangePasswordHash(passwordHasher.HashPassword(account.Email, command.NewPassword!));

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsFailure
            ? Result<bool>.Failure(saved.Error)
            : Result<bool>.Success(true);
    }
}
