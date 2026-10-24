using CampusCanteen.Api.Features.MenuItems.CreateMenuItem;
using CampusCanteen.Api.Features.MenuItems.GetMenuItemById;
using CampusCanteen.Api.Features.MenuItems.GetMenuItems;
using CampusCanteen.Api.Features.MenuItems.DeleteMenuItem;
using CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;

namespace CampusCanteen.Api.Features.MenuItems;

public static class MenuItemEndpoints
{
    public static void MapMenuItemEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/menu-items");

        CreateMenuItemEndpoint.Map(group);
        GetMenuItemByIdEndpoint.Map(group);
        
        UpdateMenuItemEndpoint.Map(group);
        GetMenuItemsEndpoint.Map(group);
        DeleteMenuItemEndpoint.Map(group);
    }
}
