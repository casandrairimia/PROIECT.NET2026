using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Features.Waitlist;

namespace CampusCanteen.Api.Features.Orders.CancelOrder;

public class CancelOrderHandler(
    IOrderRepository repository,
    IDailyMenuRepository menuRepository,
    TimeProvider timeProvider,
    WaitlistNotificationService waitlistNotificationService): ICommandHandler<CancelOrderCommand, Result<CancelOrderResponse>>
{
    public async Task<Result<CancelOrderResponse>> HandleAsync(CancelOrderCommand command,
        CancellationToken cancellationToken=default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var committed = false;

        try
        {
            var result = await repository.GetByIdForUpdateAsync(
                command.OrderId, cancellationToken);

            if (result.IsFailure)
                return Result<CancelOrderResponse>.Failure(result.Error);

            var order = result.Value;

            // Checked before Cancel so another student's order is never changed or revealed.
            if (order is null || order.StudentId != command.StudentId)
            {
                return Result<CancelOrderResponse>.Failure(
                    Error.NotFound("Order.NotFound", "Comanda nu există."));
            }

            var menu = await menuRepository.GetByIdAsync(
                order.DailyMenuId, cancellationToken);

            if (menu is null)
            {
                return Result<CancelOrderResponse>.Failure(
                    Error.NotFound("Order.MenuNotFound", "Meniul nu există."));
            }

            var cancelled = order.Cancel(timeProvider);

            if (cancelled.IsFailure)
                return Result<CancelOrderResponse>.Failure(cancelled.Error);

            foreach (var line in order.Lines)
            {
                var released = menu.ReleasePortions(
                    line.DailyMenuEntryId,
                    line.Quantity);

                if (released.IsFailure)
                    return Result<CancelOrderResponse>.Failure(released.Error);
            }

            var windowReleased = order.PickupWindow.Release();

            if (windowReleased.IsFailure)
                return Result<CancelOrderResponse>.Failure(windowReleased.Error);

            var saved = await repository.SaveChangesAsync(cancellationToken);

            if (saved.IsFailure)
                return Result<CancelOrderResponse>.Failure(saved.Error);

            committed = true;

            // Notify waitlist after successful commit
            foreach (var line in order.Lines)
            {
                await waitlistNotificationService.NotifyStockAvailableAsync(line.DailyMenuEntryId, cancellationToken);
            }

            return Result<CancelOrderResponse>.Success(
                new CancelOrderResponse(
                    order.Id,
                    order.Status.ToString()));
        }
        finally
        {
            if (!committed)
                repository.DiscardChanges();
        }
    }
}
