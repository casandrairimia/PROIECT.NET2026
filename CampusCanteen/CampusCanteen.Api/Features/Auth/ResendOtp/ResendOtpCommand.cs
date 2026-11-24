namespace CampusCanteen.Api.Features.Auth.ResendOtp;

public sealed record ResendOtpCommand(Guid? ChallengeId);
