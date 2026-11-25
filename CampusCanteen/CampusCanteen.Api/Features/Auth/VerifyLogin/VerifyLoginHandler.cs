using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Features.Auth.VerifyLogin;

// Second login step: the token is issued only after the emailed code is confirmed.
public sealed class VerifyLoginHandler(
    OtpChallengeVerifier verifier,
    IUnitOfWork unitOfWork,
    IStudentLoginSecurity security)
    : ICommandHandler<VerifyLoginCommand, Result<VerifyLoginResponse>>
{
    public async Task<Result<VerifyLoginResponse>> HandleAsync(
        VerifyLoginCommand command,
        CancellationToken cancellationToken = default)
    {
        var verified = await verifier.VerifyAsync(
            command.ChallengeId, command.Code, OtpPurpose.Login, cancellationToken);
        if (verified.IsFailure)
            return Result<VerifyLoginResponse>.Failure(verified.Error);

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        if (saved.IsFailure)
            return Result<VerifyLoginResponse>.Failure(saved.Error);

        var account = verified.Value;
        return Result<VerifyLoginResponse>.Success(
            new VerifyLoginResponse(security.IssueAccessToken(account.Id, account.Role)));
    }
}
