using CampusCanteen.Api.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;

public static class GetDailyMenusEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapGet("/", Handle).WithName("GetDailyMenus").WithSummary("Gets all daily menus");
    }

    public static async Task<IResult> Handle(IDailyMenuRepository repository, CancellationToken cancellationToken)
    {
        var request = new GetDailyMenusRequest();

        IReadOnlyList<DailyMenu> menus = await repository.GetAllAsync(cancellationToken);

        var response = menus
            .Select(menu => new GetDailyMenusResponse(
                menu.Id,
                menu.Date,
                menu.OrderCutoff,
                menu.IsPublished,
                menu.Entries
                    .Select(entry => new GetDailyMenusEntryResponse(
                        entry.Id,
                        entry.MenuItemId,
                        entry.InitialStock,
                        entry.AvailableStock,
                        entry.Version
                    ))
                    .ToList()
            ))
            .ToList();

        return TypedResults.Ok(response);
    }
}