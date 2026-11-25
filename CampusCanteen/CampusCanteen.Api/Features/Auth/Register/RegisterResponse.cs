namespace CampusCanteen.Api.Features.Auth.Register;

public sealed record RegisterResponse(
    Guid StudentId,
    bool EmailVerified,
    Guid VerificationChallengeId,
    DateTimeOffset VerificationExpiresAt);