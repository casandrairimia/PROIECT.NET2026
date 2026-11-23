namespace CampusCanteen.Api.Features.Auth.VerifyEmail;

public sealed record VerifyEmailRequest(string? Email, string? Code);
