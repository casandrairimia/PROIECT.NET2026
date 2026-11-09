namespace CampusCanteen.Api.Features.Auth.ResendVerification;

public sealed record ResendVerificationRequest(string? Email, string? Password);
