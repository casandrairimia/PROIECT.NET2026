using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Auth.VerifyLogin;

public static class VerifyLoginEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapPost("/login/verify", HandleAsync)
            .WithName("VerifyStudentLogin")
            .AllowAnonymous();
    }

    private static async Task<Results<Ok<VerifyLoginResponse>, BadRequest<string>, JsonHttpResult<string>, Conflict<string>, ProblemHttpResult>> HandleAsync(
        VerifyLoginRequest request,
        ICommandHandler<VerifyLoginCommand, Result<VerifyLoginResponse>> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new VerifyLoginCommand(request.ChallengeId, request.Code), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        return result.Error.Type switch
        {
            ErrorType.Validation => TypedResults.BadRequest(result.Error.Message),
            ErrorType.Unauthorized => TypedResults.Json(result.Error.Message, statusCode: StatusCodes.Status401Unauthorized),
            ErrorType.Conflict => TypedResults.Conflict(result.Error.Message),
            _ => TypedResults.Problem()
        };
    }
}
