using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.CreateMenuItem;

public sealed class CreateMenuItemHandler(IMenuItemRepository repository)
    : ICommandHandler<CreateMenuItemCommand, Result<CreateMenuItemResponse>>
{
    public async Task<Result<CreateMenuItemResponse>> HandleAsync(
        CreateMenuItemCommand command,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var created = MenuItem.Create(
            command.Title,
            command.Description,
            command.Price,
            command.Ingredients?.ToArray(),
            command.Allergens?.ToArray(),
            command.ImageUrl);

        if (created.IsFailure)
            return Result<CreateMenuItemResponse>.Failure(created.Error);

        var added = await repository.AddAsync(created.Value, cancellationToken);
        if (added.IsFailure)
        {
            if (added.Error.Type == ErrorType.Conflict)
                return Result<CreateMenuItemResponse>.Failure(
                    Error.Conflict("MenuItem.AlreadyExists", "Produsul exista deja!"));

            return Result<CreateMenuItemResponse>.Failure(added.Error);
        }

        return Result<CreateMenuItemResponse>.Success(
            new CreateMenuItemResponse(created.Value.Id));
    }
}
