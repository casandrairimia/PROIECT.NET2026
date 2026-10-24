using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Results;
using CampusCanteen.Api.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;

public sealed class UpdateMenuItemHandler(IMenuItemRepository repository)
    : ICommandHandler<UpdateMenuItemCommand, Result<UpdateMenuItemResponse>>
{
    public Result<UpdateMenuItemResponse> Handle(
        UpdateMenuItemCommand command, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var item = repository.GetById(command.Id);
        if (item is null)
            return Result<UpdateMenuItemResponse>.NotFound(
                "MenuItem.NotFound", "Menu item not found.");

        try
        {
            // Domeniul valideaza tot inainte sa modifice entitatea.
            item.UpdateDetails(command.Name, command.Description, command.Price);
        }
        catch (ArgumentException ex)
        {
            return Result<UpdateMenuItemResponse>.Validation("MenuItem.Invalid", ex.Message);
        }

        if (!repository.Update(item))
            return Result<UpdateMenuItemResponse>.NotFound(
                "MenuItem.NotFound", "Menu item not found.");

        return Result<UpdateMenuItemResponse>.Success(new UpdateMenuItemResponse(
            item.Id,
            item.Name,
            item.Description,
            item.Price));
    }
}
