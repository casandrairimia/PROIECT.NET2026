using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Auth.VerifyEmail;

public static class VerifyEmailEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapPost("/verify-email", HandleAsync)
            .WithName("VerifyStudentEmail")
            .AllowAnonymous();
    }

    private static async Task<Results<NoContent, BadRequest<string>, UnauthorizedHttpResult, Conflict<string>, ProblemHttpResult>> HandleAsync(
        VerifyEmailRequest request,
        ICommandHandler<VerifyEmailCommand, Result<bool>> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new VerifyEmailCommand(request.Email, request.Code), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.NoContent();

        return result.Error.Type switch
        {
            ErrorType.Validation => TypedResults.BadRequest(result.Error.Message),
            ErrorType.Unauthorized => TypedResults.Unauthorized(),
            ErrorType.Conflict => TypedResults.Conflict(result.Error.Message),
            _ => TypedResults.Problem()
        };
    }
}
