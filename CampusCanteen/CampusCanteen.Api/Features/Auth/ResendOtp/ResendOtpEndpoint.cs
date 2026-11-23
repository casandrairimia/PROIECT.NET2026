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

    private static async Task<Results<NoContent, BadRequest<string>, Conflict<string>, ProblemHttpResult>> HandleAsync(
        ResendOtpRequest request,
        ICommandHandler<ResendOtpCommand, Result<bool>> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new ResendOtpCommand(request.Email), cancellationToken);

        if (result.IsSuccess)
            return TypedResults.NoContent();

        return result.Error.Type switch
        {
            ErrorType.Validation => TypedResults.BadRequest(result.Error.Message),
            ErrorType.Conflict => TypedResults.Conflict(result.Error.Message),
            _ => TypedResults.Problem()
        };
    }
}
