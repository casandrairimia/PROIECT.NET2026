using System.Security.Claims;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Orders.PlaceOrder;

public static class PlaceOrderEndpoint
{
    public static void Map(RouteGroupBuilder group, string routeNamePrefix)
    {
        group.MapPost("/", Handle)
            .WithName($"{routeNamePrefix}PlaceOrder")
            .WithSummary("Places a student order")
            .WithOpenApi();
    }

    private static async Task<Results<Created<PlaceOrderResponse>, BadRequest<string>, NotFound<string>, Conflict<string>>> Handle(
        PlaceOrderRequest request,
        ClaimsPrincipal user,
        ICommandHandler<PlaceOrderCommand, Result<PlaceOrderResponse>> handler,
        HttpRequest httpRequest,
        CancellationToken cancellationToken)
    {
        var command = new PlaceOrderCommand(
            StudentIdentity.GetStudentId(user),
            request.DailyMenuId,
            request.PickupStartsAt,
            request.PickupEndsAt,
            request.Lines);

        var result = await handler.HandleAsync(command, cancellationToken);
        var path = httpRequest.Path.ToUriComponent().TrimEnd('/');
        var location = $"{path}/{(result.IsSuccess ? result.Value.OrderId : Guid.Empty)}";

        return ResultHttpMapper.ToCreateWithNotFoundResult(result, location);
    }
}
