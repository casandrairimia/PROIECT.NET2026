using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Features.Auth.VerifyEmail;

public sealed class VerifyEmailHandler(
    OtpChallengeVerifier verifier,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : ICommandHandler<VerifyEmailCommand, Result<bool>>
{
    public async Task<Result<bool>> HandleAsync(
        VerifyEmailCommand command,
        CancellationToken cancellationToken = default)
    {
        var verified = await verifier.VerifyAsync(
            command.ChallengeId, command.Code, OtpPurpose.EmailVerification, cancellationToken);
        if (verified.IsFailure)
            return Result<bool>.Failure(verified.Error);

        verified.Value.MarkEmailVerified(timeProvider.GetUtcNow());
        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsFailure ? Result<bool>.Failure(saved.Error) : Result<bool>.Success(true);
    }
}
