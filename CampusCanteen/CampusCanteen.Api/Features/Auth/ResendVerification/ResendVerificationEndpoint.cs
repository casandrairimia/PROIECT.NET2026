using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Auth.ResendVerification;

public static class ResendVerificationEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/resend-verification", HandleAsync)
            .WithName("ResendStudentVerification")
            .AllowAnonymous();

    private static async Task<Results<NoContent, UnauthorizedHttpResult, Conflict<string>, ProblemHttpResult>> HandleAsync(
        ResendVerificationRequest request,
        ICommandHandler<ResendVerificationCommand, Result<bool>> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new ResendVerificationCommand(request.Email, request.Password), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.NoContent();

        return result.Error.Type switch
        {
            ErrorType.Unauthorized => TypedResults.Unauthorized(),
            ErrorType.Conflict => TypedResults.Conflict(result.Error.Message),
            ErrorType.Unavailable => TypedResults.Problem(
                detail: result.Error.Message, statusCode: StatusCodes.Status503ServiceUnavailable),
            _ => TypedResults.Problem()
        };
    }
}
