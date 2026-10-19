using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Repositories;

namespace CampusCanteen.Api.Features.DailyMenus.CreateDailyMenu;

public static class CreateDailyMenuEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapPost("/", Handle).WithName("CreateDailyMenu").WithSummary("Creates a daily menu");
    }

    private static IResult Handle(CreateDailyMenuRequest request, IDailyMenuRepository repository)
    {
        if (request.Date == default)
        {
            return TypedResults.BadRequest("A valid date is required.");
        }
        
        Guid id = Guid.NewGuid();
        
        var menu = new DailyMenu(
            id,
            request.Date,
            request.OrderCutoff
        );
        
        bool added = repository.Add(menu);
        
        if (!added)
        {
            return TypedResults.Conflict("A daily menu with this ID already exists.");
        }
        
        var response = new CreateDailyMenuResponse(
            menu.Id,
            menu.Date,
            menu.OrderCutoff,
            menu.IsPublished
        );
        
        return TypedResults.Created(
            $"/api/daily-menus/{menu.Id}",
            response
        );
    }
}