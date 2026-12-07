using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Auth.ResetPassword;

public static class ResetPasswordEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapPost("/password/reset", HandleAsync)
            .WithName("ResetStudentPassword")
            .AllowAnonymous();
    }

    private static async Task<Results<NoContent, BadRequest<string>, JsonHttpResult<string>, Conflict<string>, ProblemHttpResult>> HandleAsync(
        ResetPasswordRequest request,
        ICommandHandler<ResetPasswordCommand, Result<bool>> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new ResetPasswordCommand(request.ChallengeId, request.Code, request.NewPassword), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.NoContent();

        return result.Error.Type switch
        {
            ErrorType.Validation => TypedResults.BadRequest(result.Error.Message),
            ErrorType.Unauthorized => TypedResults.Json(result.Error.Message, statusCode: StatusCodes.Status401Unauthorized),
            ErrorType.Conflict => TypedResults.Conflict(result.Error.Message),
            _ => TypedResults.Problem()
        };
    }
}
