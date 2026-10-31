using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Features.KitchenOrders.GetKitchenOrders;
using CampusCanteen.Api.Features.KitchenOrders.GetKitchenPortionsSummary;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.KitchenOrders;

public static class KitchenOrderEndpoints
{
    public static void MapKitchenOrderEndpoints(this WebApplication app)
    {
        var hasOrderReader = app.Services.GetRequiredService<IServiceProviderIsService>()
            .IsService(typeof(IOrderReadRepository));
        Map(app.MapGroup("/api/v1/kitchen/orders"), "V1", hasOrderReader);
        Map(app.MapGroup("/api/kitchen/orders"), string.Empty, hasOrderReader);
    }

    private static void Map(RouteGroupBuilder group, string prefix, bool hasOrderReader)
    {
        if (hasOrderReader)
        {
            GetKitchenOrdersEndpoint.Map(group, prefix);
            GetKitchenPortionsSummaryEndpoint.Map(group, prefix);
            return;
        }

        // Orders persistence is a separate task. Missing storage must not look like an empty kitchen.
        group.MapGet("/", Unavailable).WithName($"{prefix}GetKitchenOrders");
        group.MapGet("/summary", Unavailable).WithName($"{prefix}GetKitchenPortionsSummary");
    }

    private static ProblemHttpResult Unavailable() => TypedResults.Problem(
        statusCode: StatusCodes.Status503ServiceUnavailable,
        title: "Order storage is not available.",
        detail: "Register an IOrderReadRepository implementation to enable kitchen queries.");
}
