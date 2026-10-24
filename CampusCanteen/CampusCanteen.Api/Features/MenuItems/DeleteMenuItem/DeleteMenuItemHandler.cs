using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Results;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.DeleteMenuItem;

public sealed class DeleteMenuItemHandler(
    IMenuItemRepository repository,
    IDailyMenuRepository dailyMenuRepository)
    : ICommandHandler<DeleteMenuItemCommand, Result<bool>>
{
    public Result<bool> Handle(
        DeleteMenuItemCommand command, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (repository.GetById(command.Id) is null)
            return Result<bool>.NotFound("MenuItem.NotFound", "Menu item not found.");

        var dailyMenus = dailyMenuRepository.GetAll();

        try
        {
            // Politica ramane in domeniu; try/catch acopera doar apelul ei.
            MenuItemDeletionPolicy.EnsureCanDelete(command.Id, dailyMenus);
        }
        catch (InvalidOperationException ex)
        {
            return Result<bool>.Conflict("MenuItem.ReferencedByDailyMenu", ex.Message);
        }

        return repository.Delete(command.Id)
            ? Result<bool>.Success(true)
            : Result<bool>.NotFound("MenuItem.NotFound", "Menu item not found.");
    }
}
