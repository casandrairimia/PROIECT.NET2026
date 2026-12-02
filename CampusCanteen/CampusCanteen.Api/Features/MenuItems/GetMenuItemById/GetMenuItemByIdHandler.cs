using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.GetMenuItemById;

public sealed class GetMenuItemByIdHandler(IMenuItemRepository repository)
    : IQueryHandler<GetMenuItemByIdQuery, Result<GetMenuItemByIdResponse>>
{
    public async Task<Result<GetMenuItemByIdResponse>> HandleAsync(
        GetMenuItemByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var item = await repository.GetByIdAsync(query.Id, cancellationToken);
        if (item is null)
            return Result<GetMenuItemByIdResponse>.Failure(
                Error.NotFound("MenuItem.NotFound", "Menu item not found."));

        return Result<GetMenuItemByIdResponse>.Success(new GetMenuItemByIdResponse(
            item.Id,
            item.Title,
            item.Description,
            item.Price,
            Array.AsReadOnly(item.Ingredients.ToArray()),
            Array.AsReadOnly(item.Allergens.ToArray()),
            item.ImageUrl));
    }
}
