using System.Security.Claims;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Orders.GetOrders;

public class GetOrderEndpoint
{
    public static void Map(RouteGroupBuilder group, string routeNamePrefix)
    {
        group.MapGet("/{orderId:guid}", Handle)
            .WithName($"{routeNamePrefix}GetOrder")
            .WithSummary("Gets an order of the authenticated student by ID")
            .WithOpenApi();
    }

    private static async Task<Results<Ok<GetOrderResponse>, NotFound<string>>> Handle(Guid orderId,
        ClaimsPrincipal user,
        IQueryHandler<GetOrderQuery, Result<GetOrderResponse>> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new GetOrderQuery(orderId, StudentIdentity.GetStudentId(user)),
            cancellationToken);
        if (result.IsFailure)
        {
            return TypedResults.NotFound(result.Error.Message);
        }
        return TypedResults.Ok(result.Value);
    }
}
