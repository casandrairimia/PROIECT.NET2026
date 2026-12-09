using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Auth.ForgotPassword;

public static class ForgotPasswordEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapPost("/password/forgot", HandleAsync)
            .WithName("ForgotStudentPassword")
            .AllowAnonymous();
    }

    private static async Task<Results<Ok<ForgotPasswordResponse>, BadRequest<string>, Conflict<string>, ProblemHttpResult>> HandleAsync(
        ForgotPasswordRequest request,
        ICommandHandler<ForgotPasswordCommand, Result<ForgotPasswordResponse>> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ForgotPasswordCommand(request.Email), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        return result.Error.Type switch
        {
            ErrorType.Validation => TypedResults.BadRequest(result.Error.Message),
            ErrorType.Conflict => TypedResults.Conflict(result.Error.Message),
            _ => TypedResults.Problem()
        };
    }
}
