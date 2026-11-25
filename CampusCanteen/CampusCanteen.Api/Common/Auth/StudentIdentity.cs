using System.Security.Claims;

namespace CampusCanteen.Api.Common.Auth;

public static class StudentIdentity
{
    public static bool TryGetStudentId(ClaimsPrincipal user, out Guid studentId)
    {
        studentId = Guid.Empty;
        return user.Identity is ClaimsIdentity { IsAuthenticated: true } identity
            && Guid.TryParse(identity.FindFirst("sub")?.Value, out studentId)
            && studentId != Guid.Empty;
    }

    // Endpoints behind RequireStudent always carry a valid id; reaching the throw is a wiring bug.
    public static Guid GetStudentId(ClaimsPrincipal user) =>
        TryGetStudentId(user, out var studentId)
            ? studentId
            : throw new InvalidOperationException("The endpoint is not protected by RequireStudent.");

    // Requires a token with the Student role (403 otherwise) and answers 401 when its "sub" claim is not an account id.
    public static TBuilder RequireStudent<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder
    {
        builder.RequireAuthorization(AuthPolicies.Student);
        builder.AddEndpointFilter(async (context, next) =>
            TryGetStudentId(context.HttpContext.User, out _)
                ? await next(context)
                : TypedResults.Unauthorized());
        return builder;
    }
}
