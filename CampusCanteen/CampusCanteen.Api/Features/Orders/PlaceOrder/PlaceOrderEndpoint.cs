using System.Security.Claims;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CampusCanteen.Api.Features.Orders.PlaceOrder;

public static class PlaceOrderEndpoint
{
    public static void Map(RouteGroupBuilder group, string routeNamePrefix)
    {
        group.MapPost("/", Handle)
            .WithName($"{routeNamePrefix}PlaceOrder")
            .WithSummary("Places a student order");
    }

    private static async Task<Results<Created<PlaceOrderResponse>, BadRequest<string>, NotFound<string>, Conflict<string>, Conflict<AllergenWarning>>> Handle(
        PlaceOrderRequest request,
 		[FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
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
            request.Lines,
            request.AllergenConfirmation,
			idempotencyKey);

        var result = await handler.HandleAsync(command, cancellationToken);
        if (result.IsFailure && result.Error.Code == AllergenWarning.Code)
        {
            var matches = result.Error.FieldErrors!;
            return TypedResults.Conflict(new AllergenWarning(
                matches, AllergenWarning.GetConfirmation(command, matches)));
        }

        var path = httpRequest.Path.ToUriComponent().TrimEnd('/');
        var location = $"{path}/{(result.IsSuccess ? result.Value.OrderId : Guid.Empty)}";

        var response = ResultHttpMapper.ToCreateWithNotFoundResult(result, location);
        return response.Result switch
        {
            Created<PlaceOrderResponse> created => created,
            BadRequest<string> badRequest => badRequest,
            NotFound<string> notFound => notFound,
            Conflict<string> conflict => conflict,
            _ => throw new InvalidOperationException("Unexpected place order response.")
        };
    }
}
