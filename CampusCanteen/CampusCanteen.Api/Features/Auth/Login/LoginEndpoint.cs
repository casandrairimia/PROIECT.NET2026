using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.RateLimiting;

namespace CampusCanteen.Api.Features.Auth.Login;

public static class LoginEndpoint
{
    public const string RateLimitPolicy = "login";

    public static void Map(RouteGroupBuilder group)
    {
        group.MapPost("/login", HandleAsync)
            .WithName("LoginStudent")
            .RequireRateLimiting(RateLimitPolicy)
            .AllowAnonymous();
    }

    private static async Task<IResult> HandleAsync(
        LoginRequest request,
        ICommandHandler<LoginCommand, Result<LoginResponse>> handler,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new LoginCommand(request.Email, request.Password), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        return result.Error.Type switch
        {
            ErrorType.Validation => TypedResults.BadRequest(result.Error.Message),
            ErrorType.Unauthorized => TypedResults.Unauthorized(),
            ErrorType.Forbidden => TypedResults.Json(result.Error.Message, statusCode: StatusCodes.Status403Forbidden),
            ErrorType.Conflict => TypedResults.Conflict(result.Error.Message),
            ErrorType.TooManyRequests => TooManyRequestsResult(httpContext, result.Error),
            _ => TypedResults.Problem()
        };
    }

    private static IResult TooManyRequestsResult(HttpContext httpContext, Error error)
    {
        httpContext.Response.Headers.RetryAfter =
            (error.RetryAfterSeconds ?? 60).ToString(System.Globalization.CultureInfo.InvariantCulture);
        return TypedResults.StatusCode(StatusCodes.Status429TooManyRequests);
    }
}
