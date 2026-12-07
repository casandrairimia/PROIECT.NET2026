namespace CampusCanteen.Api.Features.Auth.ForgotPassword;

// First reset step: the password changes only in /password/reset, with the emailed code.
public sealed record ForgotPasswordResponse(Guid ChallengeId, DateTimeOffset ExpiresAt);
