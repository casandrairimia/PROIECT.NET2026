using CampusCanteen.Api.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.GetMenuItems;

public static class GetMenuItemsEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapGet("/", Handle)
            .WithName("GetMenuItems")
            .WithSummary("Gets all menu items");
    }

    private static async Task <IResult> Handle(IMenuItemRepository repository, CancellationToken cancellationToken)
    {
        var response = (await repository.GetAllAsync(cancellationToken))
            .OrderBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(item => new GetMenuItemsResponse(
                item.Id,
                item.Name,
                item.Description,
                item.Price
            ))
            .ToList();

        return TypedResults.Ok(response);
    }
}