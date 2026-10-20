namespace CampusCanteen.Api.Features.MenuItems;

public static class MenuItemsEndpoints
{
    public static void MapMenuItemsEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/menu-items");

        CreateMenuItem.CreateMenuItem.Map(group);
        GetMenuItemById.GetMenuItemById.Map(group);
    }
}