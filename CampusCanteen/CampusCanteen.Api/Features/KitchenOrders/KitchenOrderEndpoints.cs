using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Features.KitchenOrders.GetKitchenOrders;
using CampusCanteen.Api.Features.KitchenOrders.GetKitchenPortionsSummary;
using CampusCanteen.Api.Features.KitchenOrders.MarkOrderPickedUp;
using CampusCanteen.Api.Features.KitchenOrders.MarkOrderReady;
using CampusCanteen.Api.Features.KitchenOrders.MarkOrderNoShow;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.KitchenOrders;

public static class KitchenOrderEndpoints
{
    public static void MapKitchenOrderEndpoints(this WebApplication app)
    {
        var services = app.Services.GetRequiredService<IServiceProviderIsService>();
        var hasOrderReader = services.IsService(typeof(IOrderReadRepository));
        var hasOrderRepository = services.IsService(typeof(IOrderRepository));
        Map(app.MapGroup("/api/v1/kitchen/orders").RequireAuthorization(AuthPolicies.KitchenStaff),
            "V1", hasOrderReader, hasOrderRepository);
        Map(app.MapGroup("/api/kitchen/orders").RequireAuthorization(AuthPolicies.KitchenStaff),
            string.Empty, hasOrderReader, hasOrderRepository);
    }

    private static void Map(RouteGroupBuilder group, string prefix, bool hasOrderReader, bool hasOrderRepository)
    {
        if (hasOrderReader)
        {
            GetKitchenOrdersEndpoint.Map(group, prefix);
            GetKitchenPortionsSummaryEndpoint.Map(group, prefix);
        }
        else
        {
            // Orders persistence is a separate task. Missing storage must not look like an empty kitchen.
            group.MapGet("/", ReadUnavailable).WithName($"{prefix}GetKitchenOrders");
            group.MapGet("/summary", ReadUnavailable).WithName($"{prefix}GetKitchenPortionsSummary");
        }

        if (hasOrderRepository)
        {
            MarkOrderPickedUpEndpoint.Map(group, prefix);
            MarkOrderReadyEndpoint.Map(group, prefix);
            MarkOrderNoShowEndpoint.Map(group, prefix);
        }
        else
        {
            group.MapPatch("/{id:guid}/picked-up", WriteUnavailable).WithName($"{prefix}MarkOrderPickedUp");
            group.MapPatch("/{id:guid}/ready", WriteUnavailable).WithName($"{prefix}MarkOrderReady");
            group.MapPatch("/{id:guid}/no-show", WriteUnavailable).WithName($"{prefix}MarkOrderNoShow");
        }
    }

    private static ProblemHttpResult ReadUnavailable() => TypedResults.Problem(
        statusCode: StatusCodes.Status503ServiceUnavailable,
        title: "Order storage is not available.",
        detail: "Register an IOrderReadRepository implementation to enable kitchen queries.");

    private static ProblemHttpResult WriteUnavailable() => TypedResults.Problem(
        statusCode: StatusCodes.Status503ServiceUnavailable,
        title: "Order storage is not available.",
        detail: "Register an IOrderRepository implementation to enable kitchen status updates.");
}
