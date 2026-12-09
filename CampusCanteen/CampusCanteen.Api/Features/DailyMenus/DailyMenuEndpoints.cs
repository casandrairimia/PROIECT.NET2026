using CampusCanteen.Api.Features.DailyMenus.CreateDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenuById;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;
using CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.DeleteDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenuItems;
using CampusCanteen.Api.Features.DailyMenus.DuplicateDailyMenu;
using CampusCanteen.Api.Common.Auth;
namespace CampusCanteen.Api.Features.DailyMenus;


public static class DailyMenuEndpoints
{
    public static void MapDailyMenuEndpoints(this WebApplication app)
    {
        var versionedGroup = app.MapGroup("/api/v1/daily-menus");
        var catalogV2Group = app.MapGroup("/api/v2/daily-menus");
        var legacyGroup = app.MapGroup("/api/daily-menus");

        MapEndpoints(versionedGroup, "V1");
        GetDailyMenuItemsEndpoint.Map(catalogV2Group, "V2");
        MapEndpoints(legacyGroup, string.Empty);
    }

    private static void MapEndpoints(RouteGroupBuilder group, string routeNamePrefix)
    {
        // Reads stay public; writes and publishing share the same routes but require the canteen admin role.
        var adminGroup = group.MapGroup(string.Empty).RequireAuthorization(AuthPolicies.CanteenAdmin);

        CreateDailyMenuEndpoint.Map(adminGroup, routeNamePrefix);
        DuplicateDailyMenuEndpoint.Map(adminGroup, routeNamePrefix);
        GetDailyMenuByIdEndpoint.Map(group, routeNamePrefix);
        GetDailyMenusEndpoint.Map(group, routeNamePrefix);
        UpdateDailyMenuEndpoint.Map(adminGroup, routeNamePrefix);
        DeleteDailyMenuEndpoint.Map(adminGroup, routeNamePrefix);
        PublishDailyMenuEndpoint.Map(adminGroup, routeNamePrefix);
    }
}
