using CampusCanteen.Api.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.CreateDailyMenu;

public static class CreateDailyMenuEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapPost("/", Handle).WithName("CreateDailyMenu").WithSummary("Creates a daily menu");
    }

    private static IResult Handle(CreateDailyMenuRequest request, IDailyMenuRepository repository)
    {
        DailyMenu menu;
        try
        {
            menu = new DailyMenu(
                Guid.NewGuid(),
                request.Date,
                request.OrderCutoff
            );
        }
        catch (ArgumentException exception)
        {
            return TypedResults.BadRequest(exception.Message);
        }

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