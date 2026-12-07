using CampusCanteen.Api.Features.Auth.ForgotPassword;
using CampusCanteen.Api.Features.Auth.Login;
using CampusCanteen.Api.Features.Auth.Register;
using CampusCanteen.Api.Features.Auth.ResendOtp;
using CampusCanteen.Api.Features.Auth.ResetPassword;
using CampusCanteen.Api.Features.Auth.VerifyEmail;
using CampusCanteen.Api.Features.Auth.VerifyLogin;

namespace CampusCanteen.Api.Features.Auth;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/v1/auth")
            .WithTags("Auth");

        RegisterEndpoint.Map(group);
        VerifyEmailEndpoint.Map(group);
        LoginEndpoint.Map(group);
        VerifyLoginEndpoint.Map(group);
        ResendOtpEndpoint.Map(group);
        ForgotPasswordEndpoint.Map(group);
        ResetPasswordEndpoint.Map(group);
    }
}
