using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.DeleteMenuItem;

public sealed class DeleteMenuItemHandler(
    IMenuItemRepository repository,
    IDailyMenuRepository dailyMenuRepository)
    : ICommandHandler<DeleteMenuItemCommand, Result<bool>>
{
    public async Task<Result<bool>> HandleAsync(
        DeleteMenuItemCommand command,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var item = await repository.GetByIdAsync(command.Id, cancellationToken);
        if (item is null)
            return Result<bool>.Failure(
                Error.NotFound("MenuItem.NotFound", "Menu item not found."));

        var dailyMenus = await dailyMenuRepository.GetAllAsync(cancellationToken);
        var canDelete = MenuItemDeletionPolicy.EnsureCanDelete(command.Id, dailyMenus);
        if (canDelete.IsFailure)
            return canDelete;

        var deleted = await repository.DeleteAsync(command.Id, cancellationToken);
        if (deleted.IsFailure)
            return deleted;

        return Result<bool>.Success(true);
    }
}
