namespace CampusCanteen.Api.Features.Auth.ResetPassword;

public sealed record ResetPasswordRequest(Guid? ChallengeId, string? Code, string? NewPassword);
