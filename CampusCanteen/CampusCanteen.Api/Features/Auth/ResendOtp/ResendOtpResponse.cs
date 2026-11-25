namespace CampusCanteen.Api.Features.Auth.ResendOtp;

public sealed record ResendOtpResponse(Guid ChallengeId, DateTimeOffset ExpiresAt);
