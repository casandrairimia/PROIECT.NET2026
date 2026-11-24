namespace CampusCanteen.Api.Features.Auth.VerifyEmail;

public sealed record VerifyEmailRequest(Guid? ChallengeId, string? Code);
