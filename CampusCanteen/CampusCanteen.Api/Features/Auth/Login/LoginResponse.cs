namespace CampusCanteen.Api.Features.Auth.Login;

// First login step: the token comes from /login/verify after the emailed code is confirmed.
public sealed record LoginResponse(Guid ChallengeId, DateTimeOffset ExpiresAt);
