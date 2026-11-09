namespace CampusCanteen.Api.Features.Auth.ResendVerification;

public sealed record ResendVerificationCommand(string? Email, string? Password);
