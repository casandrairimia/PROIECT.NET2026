using System.Security.Claims;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Orders.CancelOrder;

public class CancelOrderEndpoint
{
    public static void Map(
        RouteGroupBuilder group,
        string routeNamePrefix)
    {
        group.MapPost("/{orderId:guid}/cancel", Handle)
            .WithName($"{routeNamePrefix}CancelOrder")
            .WithSummary("Cancels an order before the deadline");
    }

    private static async Task<Results<
        Ok<CancelOrderResponse>,
        NotFound<string>,
        Conflict<string>,
        BadRequest<string>>> Handle(
        Guid orderId,
        ClaimsPrincipal user,
        ICommandHandler<CancelOrderCommand,
            Result<CancelOrderResponse>> handler,
        CancellationToken cancellationToken)
    {
        var command = new CancelOrderCommand(orderId, StudentIdentity.GetStudentId(user));

        var result = await handler.HandleAsync(
            command, cancellationToken);

        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        return result.Error.Type switch
        {
            ErrorType.NotFound =>
                TypedResults.NotFound(result.Error.Message),

            ErrorType.Conflict =>
                TypedResults.Conflict(result.Error.Message),

            _ => TypedResults.BadRequest(result.Error.Message)
        };
    }
}