namespace CampusCanteen.Api.Features.Auth.VerifyEmail;

public sealed record VerifyEmailCommand(Guid? ChallengeId, string? Code);
