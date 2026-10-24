using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Results;
using CampusCanteen.Api.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.CreateMenuItem;

public sealed class CreateMenuItemHandler(IMenuItemRepository repository)
    : ICommandHandler<CreateMenuItemCommand, Result<CreateMenuItemResponse>>
{
    public Result<CreateMenuItemResponse> Handle(
        CreateMenuItemCommand command, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        MenuItem item;
        try
        {
            // Invariantele raman in domeniu; try/catch acopera doar constructorul.
            // ArgumentNullException deriva din ArgumentException (comportament existent).
            item = new MenuItem(
                command.Title,
                command.Description,
                command.Price,
                command.Ingredients?.ToArray()!,
                command.Allergens?.ToArray()!);
        }
        catch (ArgumentException ex)
        {
            return Result<CreateMenuItemResponse>.Validation(
                "MenuItem.Invalid", ex.Message);
        }

        if (!repository.Add(item))
            return Result<CreateMenuItemResponse>.Conflict(
                "MenuItem.Duplicate", "Produsul exista deja!");

        return Result<CreateMenuItemResponse>.Success(
            new CreateMenuItemResponse(item.Id));
    }
}
