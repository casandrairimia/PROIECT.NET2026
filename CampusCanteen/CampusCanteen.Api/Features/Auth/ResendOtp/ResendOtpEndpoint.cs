using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Auth.ResendOtp;

public static class ResendOtpEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapPost("/resend-code", HandleAsync)
            .WithName("ResendStudentVerificationCode")
            .AllowAnonymous();
    }

    private static async Task<Results<Ok<ResendOtpResponse>, BadRequest<string>, NotFound<string>, Conflict<string>, ProblemHttpResult>> HandleAsync(
        ResendOtpRequest request,
        ICommandHandler<ResendOtpCommand, Result<ResendOtpResponse>> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ResendOtpCommand(request.ChallengeId), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        return result.Error.Type switch
        {
            ErrorType.Validation => TypedResults.BadRequest(result.Error.Message),
            ErrorType.NotFound => TypedResults.NotFound(result.Error.Message),
            ErrorType.Conflict => TypedResults.Conflict(result.Error.Message),
            _ => TypedResults.Problem()
        };
    }
}
