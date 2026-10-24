using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Results;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;

namespace CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;

public sealed class UpdateDailyMenuHandler(
    IDailyMenuRepository dailyMenus,
    IMenuItemRepository menuItems)
    : ICommandHandler<UpdateDailyMenuCommand, Result<UpdateDailyMenuResponse>>
{
    public Result<UpdateDailyMenuResponse> Handle(
        UpdateDailyMenuCommand command, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var menu = dailyMenus.GetById(command.Id);
        if (menu is null)
            return Result<UpdateDailyMenuResponse>.NotFound(
                "DailyMenu.NotFound", "Daily menu not found.");

        if (command.Entries is null)
            return FieldValidation("DailyMenu.EntriesRequired", "entries", "Entries are required.");

        string[] missing = command.Entries
            .Where(e => menuItems.GetById(e.MenuItemId) is null)
            .Select(e => $"Menu item {e.MenuItemId} does not exist.")
            .ToArray();

        if (missing.Length > 0)
            return Result<UpdateDailyMenuResponse>.Validation(
                "DailyMenu.MenuItemsNotFound",
                "One or more menu items do not exist.",
                new Dictionary<string, string[]> { ["entries"] = missing });

        try
        {
            // Domeniul valideaza tot inainte de mutatii; try/catch acopera doar apelul.
            menu.UpdateMenu(
                command.Date,
                command.OrderCutoff,
                command.Entries
                    .Select(e => (e.MenuItemId, e.InitialStock))
                    .ToList());
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return FieldValidation("DailyMenu.InvalidUpdate", "dailyMenu", ex.Message);
        }

        if (!dailyMenus.Update(menu))
            return Result<UpdateDailyMenuResponse>.NotFound(
                "DailyMenu.NotFound", "Daily menu not found.");

        var entries = menu.Entries
            .Select(e => new UpdateDailyMenuEntryResponse(
                e.Id,
                e.MenuItemId,
                e.InitialStock,
                e.AvailableStock,
                e.Version))
            .ToArray();

        return Result<UpdateDailyMenuResponse>.Success(new UpdateDailyMenuResponse(
            menu.Id,
            menu.Date,
            menu.OrderCutoff,
            menu.IsPublished,
            Array.AsReadOnly(entries)));
    }

    private static Result<UpdateDailyMenuResponse> FieldValidation(
        string code, string field, string message) =>
        Result<UpdateDailyMenuResponse>.Validation(
            code,
            message,
            new Dictionary<string, string[]> { [field] = [message] });
}
