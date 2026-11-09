using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Identity.Data;

namespace CampusCanteen.Api.Features.Auth.Register;

public static class RegisterEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapPost("/register", HandleAsync)
            .WithName("RegisterStudent")
            .AllowAnonymous();
    }

    private static async Task<IResult> HandleAsync(
        RegisterRequest request,
        ICommandHandler<RegisterCommand, Result<RegisterResponse>> handler,
        CancellationToken cancellationToken)
    {
        var command = new RegisterCommand(request.Email, request.Password);
        var result = await handler.HandleAsync(command, cancellationToken);

        if (result.IsSuccess)
        {
            return Results.Json(
                result.Value,
                statusCode: StatusCodes.Status201Created);
        }

        var error = result.Error;

        return error.Type switch
        {
            ErrorType.Validation => Results.BadRequest(new { message = error.Message }),
            ErrorType.Conflict => Results.Conflict(new { message = error.Message }),
            ErrorType.Unavailable => Results.Problem(
                detail: error.Message, statusCode: StatusCodes.Status503ServiceUnavailable),
            _ => Results.Problem()
        };
    }
}
