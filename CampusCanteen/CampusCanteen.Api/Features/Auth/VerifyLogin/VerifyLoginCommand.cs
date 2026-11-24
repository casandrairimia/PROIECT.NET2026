namespace CampusCanteen.Api.Features.Auth.VerifyLogin;

public sealed record VerifyLoginCommand(Guid? ChallengeId, string? Code);
