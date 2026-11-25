using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Features.PickupWindows.GetAvailablePickupWindows;
using CampusCanteen.Api.Features.PickupWindows.SetPickupWindowCapacity;

namespace CampusCanteen.Api.Features.PickupWindows;

public static class PickupWindowEndpoints
{
    public static void MapPickupWindowEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/pickup-windows");

        // Students read available windows; only the canteen admin sets capacity.
        SetPickupWindowCapacityEndpoint.Map(
            group.MapGroup(string.Empty).RequireAuthorization(AuthPolicies.CanteenAdmin));
        GetAvailablePickupWindowsEndpoint.Map(group);
    }
}
