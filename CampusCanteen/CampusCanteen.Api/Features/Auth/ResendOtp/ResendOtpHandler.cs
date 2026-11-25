using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Features.Auth.ResendOtp;

// Replaces an unused code with a new one for the same purpose; the old code stops working.
public sealed class ResendOtpHandler(
    IOtpChallengeRepository challenges,
    IStudentAccountRepository accounts,
    OtpChallengeIssuer issuer,
    TimeProvider timeProvider)
    : ICommandHandler<ResendOtpCommand, Result<ResendOtpResponse>>
{
    public async Task<Result<ResendOtpResponse>> HandleAsync(
        ResendOtpCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.ChallengeId is not { } id || id == Guid.Empty)
        {
            return Result<ResendOtpResponse>.Failure(
                Error.Validation("Otp.InvalidInput", "Lipsește identificatorul codului."));
        }

        var previous = await challenges.GetForUpdateAsync(id, cancellationToken);
        var account = previous is null
            ? null
            : await accounts.FindByIdForUpdateAsync(previous.AccountId, cancellationToken);
        if (previous is null || account is null)
        {
            return Result<ResendOtpResponse>.Failure(
                Error.NotFound("Otp.NotFound", "Codul nu există. Reia înregistrarea sau autentificarea."));
        }

        if (previous.IsConsumed)
        {
            return Result<ResendOtpResponse>.Failure(
                Error.Conflict("Otp.AlreadyUsed", "Codul a fost deja folosit sau înlocuit."));
        }

        if (!previous.CanResend(timeProvider.GetUtcNow()))
        {
            return Result<ResendOtpResponse>.Failure(
                Error.Conflict("Otp.ResendTooSoon", "Poți cere un cod nou după un minut."));
        }

        var issued = await issuer.IssueAsync(account, previous.Purpose, cancellationToken, replaces: previous);
        return issued.IsFailure
            ? Result<ResendOtpResponse>.Failure(issued.Error)
            : Result<ResendOtpResponse>.Success(new ResendOtpResponse(issued.Value.Id, issued.Value.ExpiresAt));
    }
}
