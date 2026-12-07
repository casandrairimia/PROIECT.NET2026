namespace CampusCanteen.Api.Features.Auth.ResetPassword;

public sealed record ResetPasswordCommand(Guid? ChallengeId, string? Code, string? NewPassword);
