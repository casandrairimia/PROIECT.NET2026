using CampusCanteen.Api.Features.DailyMenus.CreateDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenuById;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;
using CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.DeleteDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;
namespace CampusCanteen.Api.Features.DailyMenus;


public static class DailyMenuEndpoints
{
    public static void MapDailyMenuEndpoints(this WebApplication app)
    {
        var versionedGroup = app.MapGroup("/api/v1/daily-menus");
        var legacyGroup = app.MapGroup("/api/daily-menus");

        MapEndpoints(versionedGroup, "V1");
        MapEndpoints(legacyGroup, string.Empty);
    }

    private static void MapEndpoints(RouteGroupBuilder group, string routeNamePrefix)
    {
        CreateDailyMenuEndpoint.Map(group, routeNamePrefix);
        GetDailyMenuByIdEndpoint.Map(group, routeNamePrefix);
        GetDailyMenusEndpoint.Map(group, routeNamePrefix);
        UpdateDailyMenuEndpoint.Map(group, routeNamePrefix);
        DeleteDailyMenuEndpoint.Map(group, routeNamePrefix);
        PublishDailyMenuEndpoint.Map(group, routeNamePrefix);
    }
}
