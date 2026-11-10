namespace CampusCanteen.Api.Features.Auth.Login;

public sealed record LoginCommand(string? Email, string? Password);
