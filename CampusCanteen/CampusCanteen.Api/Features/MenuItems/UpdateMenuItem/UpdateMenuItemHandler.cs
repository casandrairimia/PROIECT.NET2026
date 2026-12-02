using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;

public sealed class UpdateMenuItemHandler(IMenuItemRepository repository)
    : ICommandHandler<UpdateMenuItemCommand, Result<UpdateMenuItemResponse>>
{
    public async Task<Result<UpdateMenuItemResponse>> HandleAsync(
        UpdateMenuItemCommand command,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var item = await repository.GetByIdAsync(command.Id, cancellationToken);
        if (item is null)
            return Result<UpdateMenuItemResponse>.Failure(
                Error.NotFound("MenuItem.NotFound", "Menu item not found."));

        var updated = item.UpdateDetails(command.Name, command.Description, command.Price, command.ImageUrl);
        if (updated.IsFailure)
            return Result<UpdateMenuItemResponse>.Failure(updated.Error);

        var saved = await repository.UpdateAsync(item, cancellationToken);
        if (saved.IsFailure)
            return Result<UpdateMenuItemResponse>.Failure(saved.Error);

        return Result<UpdateMenuItemResponse>.Success(new UpdateMenuItemResponse(
            item.Id,
            item.Name,
            item.Description,
            item.Price));
    }
}
