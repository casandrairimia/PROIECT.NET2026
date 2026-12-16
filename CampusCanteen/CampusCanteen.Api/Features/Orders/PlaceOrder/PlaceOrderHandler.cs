using System.Security.Cryptography;
using System.Text.Json;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Domain.StudentProfiles;

namespace CampusCanteen.Api.Features.Orders.PlaceOrder;

public sealed class PlaceOrderHandler(
    IDailyMenuRepository menuRepository,
    IMenuItemRepository menuItemRepository,
    IPickupWindowRepository pickupWindowRepository,
    IOrderRepository orderRepository,
    IStudentProfileRepository profileRepository,
    TimeProvider timeProvider,
    TimeZoneInfo campusTimeZone)
    : ICommandHandler<PlaceOrderCommand, Result<PlaceOrderResponse>>
{
    public async Task<Result<PlaceOrderResponse>> HandleAsync(PlaceOrderCommand command,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (command.IdempotencyKey is null)
            return await PlaceNewAsync(command, null, cancellationToken);

        var requestHash = ComputeRequestHash(command);
        var replay = await TryReplayAsync(command, requestHash, cancellationToken);
        if (replay is not null)
            return replay;

        var result = await PlaceNewAsync(command, requestHash, cancellationToken);

        // A concurrent request with the same key may have committed first; return its order.
        if (result.IsFailure)
            return await TryReplayAsync(command, requestHash, cancellationToken) ?? result;

        return result;
    }

    private async Task<Result<PlaceOrderResponse>?> TryReplayAsync(
        PlaceOrderCommand command, string requestHash, CancellationToken cancellationToken)
    {
        var existing = await orderRepository.GetIdempotencyKeyAsync(
            command.StudentId, command.IdempotencyKey!, cancellationToken);
        if (existing is null)
            return null;

        if (existing.RequestHash != requestHash)
            return Result<PlaceOrderResponse>.Failure(Error.Conflict(
                "Order.IdempotencyKeyReused",
                "Cheia a fost folosită pentru o altă comandă."));

        var existingOrder = await orderRepository.GetByIdAsync(existing.OrderId, cancellationToken);
        if (existingOrder.IsFailure || existingOrder.Value is null)
            return Result<PlaceOrderResponse>.Failure(Error.NotFound("Order.NotFound", "Comanda nu există."));
        var existingPickupCode = existingOrder.Value.Status is OrderStatus.Placed or OrderStatus.Ready &&
            existingOrder.Value.PickupWindow.StartsAt <= timeProvider.GetUtcNow() &&
            existingOrder.Value.PickupWindow.EndsAt > timeProvider.GetUtcNow()
                ? existingOrder.Value.PickupCode : null;
        return Result<PlaceOrderResponse>.Success(new PlaceOrderResponse(existing.OrderId, existingPickupCode));
    }

    // The key and the allergen confirmation do not change which order is requested.
    private static string ComputeRequestHash(PlaceOrderCommand command) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(
            command with { IdempotencyKey = null, AllergenConfirmation = null })));

    private async Task<Result<PlaceOrderResponse>> PlaceNewAsync(PlaceOrderCommand command,
        string? requestHash, CancellationToken cancellationToken)
    {
        if (command.Lines is null)
        {
            return Result<PlaceOrderResponse>.Failure(Error.Validation("Order.EmptyLines",
                "Comanda trebuie să conțină cel puțin un preparat."));
        }
        var menu = await menuRepository.GetByIdAsync(command.DailyMenuId, cancellationToken);
        if (menu is null)
        {
            return Result<PlaceOrderResponse>.Failure(Error.NotFound("Order.MenuNotFound",
                "Meniul nu există."));
        }

        var pickupWindow = await pickupWindowRepository.GetByStartAsync(
            command.PickupStartsAt,
            cancellationToken);

        if (pickupWindow is null)
        {
            return Result<PlaceOrderResponse>.Failure(
                Error.NotFound(
                    "Order.PickupWindowNotFound",
                    "Intervalul de ridicare nu există."));
        }
        if (pickupWindow.EndsAt != command.PickupEndsAt)
        {
            return Result<PlaceOrderResponse>.Failure(
                Error.Validation(
                    "Order.PickupWindowMismatch",
                    "Ora de final nu corespunde intervalului ales."));
        }
        var profile = await profileRepository.GetAsync(command.StudentId, cancellationToken);
        var allergens = new HashSet<string>(profile?.Allergens ?? [], StringComparer.OrdinalIgnoreCase);
        var matches = new SortedDictionary<string, string[]>(StringComparer.Ordinal);
        var lines = new List<OrderLine>();
        foreach (var requestedLine in command.Lines)
        {
            if (requestedLine is null)
            {
                return Result<PlaceOrderResponse>.Failure(Error.Validation( "Order.NullLine",
                    "Lista nu poate conține preparate nule."));
            }

            var entryResult = menu.GetEntry(
                requestedLine.DailyMenuEntryId);

            if (entryResult.IsFailure)
            {
                return Result<PlaceOrderResponse>.Failure(
                    entryResult.Error);
            }

            var entry = entryResult.Value;

            var menuItem = await menuItemRepository.GetByIdAsync(
                entry.MenuItemId,
                cancellationToken);
            if (menuItem is null)
            {
                return Result<PlaceOrderResponse>.Failure(
                    Error.NotFound(
                        "Order.MenuItemNotFound",
                        "Preparatul nu există."));
            }
            
            var lineResult = OrderLine.Create(
                entry.Id,
                requestedLine.Quantity,
                menuItem.Price);

            if (lineResult.IsFailure)
            {
                return Result<PlaceOrderResponse>.Failure(
                    lineResult.Error);
            }
            lines.Add(lineResult.Value);

            var matchedAllergens = menuItem.Allergens.Select(value => value.Trim())
                .Where(allergens.Contains)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Order(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            if (matchedAllergens.Length > 0)
            {
                matches[menuItem.Title] = matches.TryGetValue(menuItem.Title, out var existing)
                    ? existing.Union(matchedAllergens, StringComparer.OrdinalIgnoreCase).ToArray()
                    : matchedAllergens;
            }
        }
        var orderResult = Order.Create(
            command.StudentId,
            menu.Id,
            menu.Date,
            pickupWindow,
            lines,
            timeProvider,
            campusTimeZone);
        if (orderResult.IsFailure)
        {
            return Result<PlaceOrderResponse>.Failure(
                orderResult.Error);
        }

        if (matches.Count > 0 && command.AllergenConfirmation != AllergenWarning.GetConfirmation(command, matches))
            return Result<PlaceOrderResponse>.Failure(new Error(
                AllergenWarning.Code, "Comanda conține alergeni din profilul tău.",
                ErrorType.Conflict, matches));

        var order = orderResult.Value;

        OrderIdempotencyKey? idempotencyKey = null;
        if (requestHash is not null)
        {
            var keyResult = OrderIdempotencyKey.Create(command.StudentId, command.IdempotencyKey!,
                requestHash, order.Id, timeProvider.GetUtcNow());
            if (keyResult.IsFailure)
                return Result<PlaceOrderResponse>.Failure(keyResult.Error);

            idempotencyKey = keyResult.Value;
        }

        var committed = false;
        try
        {
            foreach (var line in order.Lines)
            {
                var reservation = menu.ReservePortions(
                    line.DailyMenuEntryId,
                    line.Quantity);

                if (reservation.IsFailure)
                    return Result<PlaceOrderResponse>.Failure(reservation.Error);
            }

            var pickupReservation = pickupWindow.Reserve();
            if (pickupReservation.IsFailure)
                return Result<PlaceOrderResponse>.Failure(pickupReservation.Error);

            var saved = await orderRepository.SaveAsync(
                order, menu, pickupWindow, idempotencyKey, cancellationToken);

            if (saved.IsFailure)
                return Result<PlaceOrderResponse>.Failure(saved.Error);

            committed = true;
            var pickupCode = order.PickupWindow.StartsAt <= timeProvider.GetUtcNow()
                && order.PickupWindow.EndsAt > timeProvider.GetUtcNow() ? order.PickupCode : null;
            return Result<PlaceOrderResponse>.Success(new PlaceOrderResponse(order.Id, pickupCode));
        }
        finally
        {
            // A later failure must not leave earlier reservations pending in this scope.
            if (!committed)
                orderRepository.DiscardChanges();
        }
    }
}
