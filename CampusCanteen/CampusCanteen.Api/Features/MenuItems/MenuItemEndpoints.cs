using CampusCanteen.Api.Features.MenuItems.GetMenuItems;
using CampusCanteen.Api.Features.MenuItems.DeleteMenuItem;
using CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;

namespace CampusCanteen.Api.Features.MenuItems;

public static class MenuItemEndpoints
{
    public static void MapMenuItemEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/menu-items");

        CreateMenuItem.CreateMenuItem.Map(group);
        GetMenuItemById.GetMenuItemById.Map(group);
        
        UpdateMenuItemEndpoint.Map(group);
        GetMenuItemsEndpoint.Map(group);
        DeleteMenuItemEndpoint.Map(group);
    }
}
