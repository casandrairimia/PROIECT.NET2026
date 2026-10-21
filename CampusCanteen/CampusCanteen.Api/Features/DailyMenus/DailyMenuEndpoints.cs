using CampusCanteen.Api.Features.DailyMenus.CreateDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenuById;
using CampusCanteen.Api.Features.DailyMenus.DeleteDailyMenu;

namespace CampusCanteen.Api.Features.DailyMenus;

public static class DailyMenuEndpoints
{
    public static void MapDailyMenuEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/daily-menus");

        CreateDailyMenuEndpoint.Map(group);
        GetDailyMenuByIdEndpoint.Map(group);
        DeleteDailyMenuEndpoint.Map(group);
    }
}
