using System.Security.Claims;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Orders.PrepareOrderReorder;

public static class PrepareOrderReorderEndpoint
{
    public static void Map(RouteGroupBuilder group, string routeNamePrefix)
    {
        group.MapPost("/{orderId:guid}/reorder-preview", Handle)
            .WithName($"{routeNamePrefix}PrepareOrderReorder")
            .WithSummary("Prepares an order again using available items in a selected published menu");
    }

    private static async Task<Results<Ok<PrepareOrderReorderResponse>, BadRequest<string>, NotFound<string>, Conflict<string>>> Handle(
        Guid orderId,
        PrepareOrderReorderRequest request,
        ClaimsPrincipal user,
        IQueryHandler<PrepareOrderReorderQuery, Result<PrepareOrderReorderResponse>> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new PrepareOrderReorderQuery(
                StudentIdentity.GetStudentId(user), orderId, request.DailyMenuId),
            cancellationToken);

        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        return result.Error.Type switch
        {
            ErrorType.Validation => TypedResults.BadRequest(result.Error.Message),
            ErrorType.NotFound => TypedResults.NotFound(result.Error.Message),
            ErrorType.Conflict => TypedResults.Conflict(result.Error.Message),
            _ => throw new InvalidOperationException($"Unexpected reorder error {result.Error.Code}.")
        };
    }
}
