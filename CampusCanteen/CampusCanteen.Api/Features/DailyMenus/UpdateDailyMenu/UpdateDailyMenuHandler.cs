using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Features.Waitlist;

namespace CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;

public sealed class UpdateDailyMenuHandler(
    IDailyMenuRepository dailyMenus,
    IMenuItemRepository menuItems,
    WaitlistNotificationService waitlistNotificationService)
    : ICommandHandler<UpdateDailyMenuCommand, Result<UpdateDailyMenuResponse>>
{
    public async Task<Result<UpdateDailyMenuResponse>> HandleAsync(
        UpdateDailyMenuCommand command,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var menu = await dailyMenus.GetByIdAsync(command.Id, cancellationToken);
        if (menu is null)
            return Result<UpdateDailyMenuResponse>.Failure(
                Error.NotFound("DailyMenu.NotFound", "Daily menu not found."));

        if (command.Entries is null)
            return Result<UpdateDailyMenuResponse>.Failure(
                Error.Validation("entries", "Entries are required."));

        if (command.Entries.Any(e => e is null))
            return Result<UpdateDailyMenuResponse>.Failure(
                Error.Validation("entries", "Entries cannot contain null values."));

        var existingIds = (await menuItems.GetAllAsync(cancellationToken))
            .Select(item => item.Id)
            .ToHashSet();

        var missingItems = command.Entries
            .Where(e => e is not null && !existingIds.Contains(e.MenuItemId))
            .Select(e => $"Menu item {e!.MenuItemId} does not exist.")
            .ToArray();

        if (missingItems.Length > 0)
        {
            var fieldErrors = new Dictionary<string, string[]> { ["entries"] = missingItems };
            return Result<UpdateDailyMenuResponse>.Failure(
                Error.ValidationWithFields("entries", "One or more menu items do not exist.", fieldErrors));
        }

        var updated = menu.UpdateMenu(
            command.Date,
            command.OrderCutoff,
            command.Entries
                .Where(e => e is not null)
                .Select(e => (e!.MenuItemId, e.InitialStock))
                .ToList());

        if (updated.IsFailure)
            return Result<UpdateDailyMenuResponse>.Failure(updated.Error);

        var saved = await dailyMenus.UpdateAsync(menu, cancellationToken);
        if (saved.IsFailure)
            return Result<UpdateDailyMenuResponse>.Failure(saved.Error);

        // Notify waitlist for entries that had stock increased
        foreach (var entry in menu.Entries)
        {
            if (entry.AvailableStock > 0)
                await waitlistNotificationService.NotifyStockAvailableAsync(entry.Id, cancellationToken);
        }

        var entries = menu.Entries
            .Select(e => new UpdateDailyMenuEntryResponse(
                e.Id,
                e.MenuItemId,
                e.InitialStock,
                e.AvailableStock,
                e.Version))
            .ToList();

        return Result<UpdateDailyMenuResponse>.Success(new UpdateDailyMenuResponse(
            menu.Id,
            menu.Date,
            menu.OrderCutoff,
            menu.IsPublished,
            Array.AsReadOnly(entries.ToArray())));
    }
}
