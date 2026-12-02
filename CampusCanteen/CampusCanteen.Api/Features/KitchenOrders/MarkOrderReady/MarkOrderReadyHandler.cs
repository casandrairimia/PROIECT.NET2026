using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.Orders;

namespace CampusCanteen.Api.Features.KitchenOrders.MarkOrderReady;

public sealed class MarkOrderReadyHandler(IOrderRepository repository)
    : ICommandHandler<MarkOrderReadyCommand, Result<bool>>
{
    public async Task<Result<bool>> HandleAsync(
        MarkOrderReadyCommand command, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (command.Id == Guid.Empty)
            return Result<bool>.Failure(Error.Validation("Order.EmptyId", "Order ID cannot be empty."));

        var loaded = await repository.GetByIdForUpdateAsync(command.Id, cancellationToken);
        if (loaded.IsFailure)
            return Result<bool>.Failure(loaded.Error);
        var order = loaded.Value;
        if (order is null)
            return Result<bool>.Failure(Error.NotFound("Order.NotFound", "Order not found."));

        var changed = order.MarkReady();
        if (changed.IsFailure)
            return changed;

        return await repository.SaveChangesAsync(cancellationToken);
    }
}
