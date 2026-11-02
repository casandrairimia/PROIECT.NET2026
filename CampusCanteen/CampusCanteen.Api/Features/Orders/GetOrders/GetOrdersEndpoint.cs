using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.Orders;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Orders.GetOrders;

public static class GetOrdersEndpoint
{
    public static void Map(
        RouteGroupBuilder group,
        string routeNamePrefix)
    {
        group.MapGet("/student/{studentId:guid}", Handle)
            .WithName($"{routeNamePrefix}GetOrders")
            .WithSummary("Gets the order history of a student");
    }

    private static async Task<
        Results<Ok<GetOrdersResponse>, BadRequest<string>>> Handle(
        Guid studentId,
        IQueryHandler<GetOrdersQuery, Result<GetOrdersResponse>> handler,
        CancellationToken cancellationToken,
        OrderStatus? status = null,
        int page = 1,
        int pageSize = 10)
    {
        var query = new GetOrdersQuery(
            studentId, status, page, pageSize);

        var result = await handler.HandleAsync(
            query, cancellationToken);

        if (result.IsFailure)
            return TypedResults.BadRequest(result.Error.Message);

        return TypedResults.Ok(result.Value);
    }
}