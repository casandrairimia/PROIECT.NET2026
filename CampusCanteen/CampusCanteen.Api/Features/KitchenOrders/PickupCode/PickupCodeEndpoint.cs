using CampusCanteen.Api.Common.Http;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.KitchenOrders.PickupCode;

public static class PickupCodeEndpoint
{
    public static void Map(RouteGroupBuilder group, string routeNamePrefix)
    {
        group.MapPost("/verify-pickup", Verify).WithName($"{routeNamePrefix}VerifyPickupCode")
            .WithSummary("Looks up an order by pickup code without changing its status");
        group.MapPost("/confirm-pickup", Confirm).WithName($"{routeNamePrefix}ConfirmPickupCode")
            .WithSummary("Confirms handover and consumes the order pickup code");
    }

    private static async Task<Results<Ok<PickupCodeSummary>, NotFound, BadRequest<string>, Conflict<string>>> Verify(
        PickupCodeRequest request, PickupCodeHandler handler, CancellationToken cancellationToken) =>
        ResultHttpMapper.ToOkWithValidationAndConflictResult(
            await handler.VerifyAsync(request.Code, cancellationToken));

    private static async Task<Results<Ok<PickupCodeSummary>, NotFound, BadRequest<string>, Conflict<string>>> Confirm(
        PickupCodeRequest request, PickupCodeHandler handler, CancellationToken cancellationToken) =>
        ResultHttpMapper.ToOkWithValidationAndConflictResult(
            await handler.ConfirmAsync(request.Code, cancellationToken));
}
