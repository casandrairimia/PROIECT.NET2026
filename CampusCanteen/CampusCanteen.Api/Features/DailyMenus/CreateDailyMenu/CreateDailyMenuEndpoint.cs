using CampusCanteen.Api.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.CreateDailyMenu;

public static class CreateDailyMenuEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapPost("/", Handle).WithName("CreateDailyMenu").WithSummary("Creates a daily menu");
    }

    private static async Task<IResult> Handle(CreateDailyMenuRequest request, IDailyMenuRepository repository, CancellationToken cancellationToken)
    {
        var result = DailyMenu.Create(request.Date, request.OrderCutoff);
        if (result.IsFailure)
            return TypedResults.BadRequest(result.Error.Message);

        var menu = result.Value;
        var added = await repository.AddAsync(menu, cancellationToken);
        
        if (added.IsFailure)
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
