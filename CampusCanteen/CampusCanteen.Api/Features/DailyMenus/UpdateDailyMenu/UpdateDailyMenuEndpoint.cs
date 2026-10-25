using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;

namespace CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;

public static class UpdateDailyMenuEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapPut("/{id:guid}", Handle).WithName("UpdateDailyMenu").WithSummary("Updates a daily menu");
    }

    public static IResult Handle(
        Guid id,
        UpdateDailyMenuRequest request,
        IDailyMenuRepository dailyMenus,
        IMenuItemRepository menuItems)
    {
        DailyMenu? menu = dailyMenus.GetById(id);
        if (menu is null)
            return TypedResults.NotFound();

        if (request.Entries is null)
            return ValidationError("entries", "Entries are required.");

        string[] missing = request.Entries
            .Where(e => menuItems.GetById(e.MenuItemId) is null)
            .Select(e => $"Menu item {e.MenuItemId} does not exist.")
            .ToArray();

        if (missing.Length > 0)
            return TypedResults.ValidationProblem(
                new Dictionary<string, string[]> { ["entries"] = missing });

        var updated = menu.UpdateMenu(
                request.Date,
                request.OrderCutoff,
                request.Entries
                    .Select(e => (e.MenuItemId, e.InitialStock))
                    .ToList());
        if (updated.IsFailure)
        {
            return ValidationError("dailyMenu", updated.Error.Message);
        }

        var saved = dailyMenus.Update(menu);
        if (saved.IsFailure)
            return TypedResults.NotFound();

        var response = new UpdateDailyMenuResponse(
            menu.Id,
            menu.Date,
            menu.OrderCutoff,
            menu.IsPublished,
            menu.Entries
                .Select(e => new UpdateDailyMenuEntryResponse(
                    e.Id,
                    e.MenuItemId,
                    e.InitialStock,
                    e.AvailableStock,
                    e.Version))
                .ToList());

        return TypedResults.Ok(response);
    }

    private static IResult ValidationError(string key, string message) =>
        TypedResults.ValidationProblem(
            new Dictionary<string, string[]> { [key] = [message] });
}
