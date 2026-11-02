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
            .WithSummary("Gets an order by ID")
            .WithOpenApi();
    }

    private static async Task<Results<Ok<GetOrderResponse>, NotFound<string>>> Handle(Guid orderId,
        IQueryHandler<GetOrderQuery, Result<GetOrderResponse>> handler,
        CancellationToken cancellationToken)

    {
        var result = await handler.HandleAsync(new GetOrderQuery(orderId),
            cancellationToken);
        if (result.IsFailure)
        {
            return TypedResults.NotFound(result.Error.Message);
        
        }
        return TypedResults.Ok(result.Value);
    }
}