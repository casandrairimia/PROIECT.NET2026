using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Features.MenuItems.CreateMenuItem;
using CampusCanteen.Api.Features.MenuItems.GetMenuItemById;
using CampusCanteen.Api.Features.MenuItems.GetMenuItems;
using CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;
using CampusCanteen.Api.Features.MenuItems.DeleteMenuItem;

namespace CampusCanteen.Api.Features.MenuItems;

public static class MenuItemEndpoints
{
    public static void MapMenuItemEndpoints(this WebApplication app)
    {
        var versionedGroup = app.MapGroup("/api/v1/menu-items");
        var legacyGroup = app.MapGroup("/api/menu-items");

        MapEndpoints(versionedGroup, "V1");
        MapEndpoints(legacyGroup, string.Empty);
    }

    private static void MapEndpoints(RouteGroupBuilder group, string routeNamePrefix)
    {
        // Reads stay public; writes share the same routes but require the canteen admin role.
        var adminGroup = group.MapGroup(string.Empty).RequireAuthorization(AuthPolicies.CanteenAdmin);

        CreateMenuItemEndpoint.Map(adminGroup, routeNamePrefix);
        GetMenuItemByIdEndpoint.Map(group, routeNamePrefix);
        GetMenuItemsEndpoint.Map(group, routeNamePrefix);
        UpdateMenuItemEndpoint.Map(adminGroup, routeNamePrefix);
        DeleteMenuItemEndpoint.Map(adminGroup, routeNamePrefix);
    }
}
