namespace CampusCanteen.Api.Features.Auth.VerifyLogin;

public sealed record VerifyLoginRequest(Guid? ChallengeId, string? Code);
