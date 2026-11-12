using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Domain.Orders;

namespace CampusCanteen.Api.Features.Orders.PrepareOrderReorder;

public sealed class PrepareOrderReorderHandler(
    IOrderRepository orderRepository,
    IDailyMenuRepository menuRepository,
    IMenuItemRepository menuItemRepository)
    : IQueryHandler<PrepareOrderReorderQuery, Result<PrepareOrderReorderResponse>>
{
    public async Task<Result<PrepareOrderReorderResponse>> HandleAsync(
        PrepareOrderReorderQuery query,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (query.StudentId == Guid.Empty || query.OrderId == Guid.Empty || query.DailyMenuId == Guid.Empty)
        {
            return Result<PrepareOrderReorderResponse>.Failure(
                Error.Validation("Order.InvalidReorderRequest", "Student, order and menu IDs are required."));
        }

        var previousResult = await orderRepository.GetByIdAsync(query.OrderId, cancellationToken);
        if (previousResult.IsFailure || previousResult.Value is null ||
            previousResult.Value.StudentId != query.StudentId)
        {
            return Result<PrepareOrderReorderResponse>.Failure(
                Error.NotFound("Order.NotFound", "Comanda nu există."));
        }

        var previousOrder = previousResult.Value;
        var previousMenu = await menuRepository.GetByIdAsync(previousOrder.DailyMenuId, cancellationToken);
        if (previousMenu is null)
        {
            return Result<PrepareOrderReorderResponse>.Failure(
                Error.Conflict("Order.PreviousMenuUnavailable", "Meniul comenzii inițiale nu mai este disponibil."));
        }

        var currentMenu = await menuRepository.GetByIdAsync(query.DailyMenuId, cancellationToken);
        if (currentMenu is null)
        {
            return Result<PrepareOrderReorderResponse>.Failure(
                Error.NotFound("Order.MenuNotFound", "Meniul selectat nu există."));
        }

        if (!currentMenu.IsPublished)
        {
            return Result<PrepareOrderReorderResponse>.Failure(
                Error.Conflict("Order.MenuNotPublished", "Poți reordona doar dintr-un meniu publicat."));
        }

        var currentEntries = currentMenu.Entries.ToDictionary(entry => entry.MenuItemId);
        var lines = new List<PrepareOrderReorderLineResponse>();
        var unavailable = new List<UnavailableOrderReorderLineResponse>();

        foreach (var previousLine in previousOrder.Lines)
        {
            var previousEntry = previousMenu.Entries
                .SingleOrDefault(entry => entry.Id == previousLine.DailyMenuEntryId);
            if (previousEntry is null)
            {
                return Result<PrepareOrderReorderResponse>.Failure(
                    Error.Conflict("Order.PreviousItemUnavailable", "Un preparat din comanda inițială nu mai poate fi identificat."));
            }

            var menuItem = await menuItemRepository.GetByIdAsync(previousEntry.MenuItemId, cancellationToken);
            var itemName = menuItem?.Title ?? "Preparat indisponibil";

            if (!currentEntries.TryGetValue(previousEntry.MenuItemId, out var currentEntry))
            {
                unavailable.Add(new UnavailableOrderReorderLineResponse(
                    previousEntry.MenuItemId, itemName, previousLine.Quantity, 0,
                    "Preparatul nu se află în meniul selectat."));
                continue;
            }

            if (menuItem is null)
            {
                unavailable.Add(new UnavailableOrderReorderLineResponse(
                    previousEntry.MenuItemId, itemName, previousLine.Quantity, currentEntry.AvailableStock,
                    "Preparatul nu mai este disponibil."));
                continue;
            }

            if (currentEntry.AvailableStock < previousLine.Quantity)
            {
                unavailable.Add(new UnavailableOrderReorderLineResponse(
                    menuItem.Id, menuItem.Title, previousLine.Quantity, currentEntry.AvailableStock,
                    "Stoc insuficient pentru cantitatea din comanda inițială."));
                continue;
            }

            lines.Add(new PrepareOrderReorderLineResponse(
                currentEntry.Id, menuItem.Id, menuItem.Title, previousLine.Quantity));
        }

        return Result<PrepareOrderReorderResponse>.Success(
            new PrepareOrderReorderResponse(query.DailyMenuId, lines, unavailable));
    }
}
