using CampusCanteen.Api.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenuById;

public class GetDailyMenuByIdEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapGet("/{id:guid}", Handle).WithName("GetDailyMenuById").WithSummary("Gets a daily menu by ID");
    }

    private static async Task<IResult> Handle(Guid id, IDailyMenuRepository repository, CancellationToken cancellationToken)
    {
        var request = new GetDailyMenuByIdRequest(id);

        if (request.Id == Guid.Empty)
        {
            return TypedResults.BadRequest("Daily menu ID cannot be empty.");
        }
        
        var menu = await repository.GetByIdAsync(request.Id, cancellationToken);

        if (menu is null)
        {
            return TypedResults.NotFound();
        }

        var entries = menu.Entries
            .Select(entry => new DailyMenuEntryResponse(
                entry.Id,
                entry.MenuItemId,
                entry.InitialStock,
                entry.AvailableStock,
                entry.Version
            ))
            .ToList();

        var response = new GetDailyMenuByIdResponse(
            menu.Id,
            menu.Date,
            menu.OrderCutoff,
            menu.IsPublished,
            entries
        );

        return TypedResults.Ok(response);
    }
}