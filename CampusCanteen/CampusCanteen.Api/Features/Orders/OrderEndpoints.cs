using CampusCanteen.Api.Features.Orders.CancelOrder;
using CampusCanteen.Api.Features.Orders.GetOrders;
using CampusCanteen.Api.Features.Orders.PlaceOrder;

namespace CampusCanteen.Api.Features.Orders;

public static class OrderEndpoints
{
    public static void MapOrderEndpoints(this WebApplication app)
    {
        var versionedGroup = app.MapGroup("/api/v1/orders");
        var legacyGroup = app.MapGroup("/api/orders");
        

        MapEndpoints(versionedGroup, "V1");
        MapEndpoints(legacyGroup, string.Empty);
    }

    private static void MapEndpoints(RouteGroupBuilder group, string routeNamePrefix)
    {
        PlaceOrderEndpoint.Map(group, routeNamePrefix);
        GetOrderEndpoint.Map(group, routeNamePrefix);
        GetOrdersEndpoint.Map(group, routeNamePrefix);
        CancelOrderEndpoint.Map(group, routeNamePrefix);

    }
}
