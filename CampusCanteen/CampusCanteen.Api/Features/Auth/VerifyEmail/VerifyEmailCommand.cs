namespace CampusCanteen.Api.Features.Auth.VerifyEmail;

public sealed record VerifyEmailCommand(string? Email, string? Code);
