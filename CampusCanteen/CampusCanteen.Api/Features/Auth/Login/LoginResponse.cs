namespace CampusCanteen.Api.Features.Auth.Login;

// The access token is issued directly after the password and verified email checks.
public sealed record LoginResponse(string AccessToken);
