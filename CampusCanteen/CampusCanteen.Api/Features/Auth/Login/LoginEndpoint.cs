using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Auth.Login;

public static class LoginEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapPost("/login", HandleAsync)
            .WithName("LoginStudent")
            .AllowAnonymous();
    }

    private static async Task<Results<Ok<LoginResponse>, BadRequest<string>, UnauthorizedHttpResult, JsonHttpResult<string>, Conflict<string>, ProblemHttpResult>> HandleAsync(
        LoginRequest request,
        ICommandHandler<LoginCommand, Result<LoginResponse>> handler,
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
            _ => TypedResults.Problem()
        };
    }
}
