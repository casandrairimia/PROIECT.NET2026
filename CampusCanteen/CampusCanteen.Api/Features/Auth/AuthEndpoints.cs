using CampusCanteen.Api.Features.Auth.Login;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Features.Auth.Register;
using CampusCanteen.Api.Features.Auth.ResendVerification;
using CampusCanteen.Api.Features.Auth.VerifyEmail;

namespace CampusCanteen.Api.Features.Auth;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app, EmailVerificationPolicy emailVerification)
    {
        var group = app.MapGroup("/api/v1/auth")
            .WithTags("Auth");

        RegisterEndpoint.Map(group);
        LoginEndpoint.Map(group);

        if (emailVerification.Enabled)
        {
            VerifyEmailEndpoint.Map(group);
            ResendVerificationEndpoint.Map(group);
        }
    }
}
