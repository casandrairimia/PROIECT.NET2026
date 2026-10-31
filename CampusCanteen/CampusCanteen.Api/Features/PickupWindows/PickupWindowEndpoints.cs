using CampusCanteen.Api.Features.PickupWindows.GetAvailablePickupWindows;
using CampusCanteen.Api.Features.PickupWindows.SetPickupWindowCapacity;

namespace CampusCanteen.Api.Features.PickupWindows;

public static class PickupWindowEndpoints
{
    public static void MapPickupWindowEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/pickup-windows");

        SetPickupWindowCapacityEndpoint.Map(group);
        GetAvailablePickupWindowsEndpoint.Map(group);
    }
}
