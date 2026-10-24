using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Results;
using CampusCanteen.Api.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.GetMenuItemById;

public sealed class GetMenuItemByIdHandler(IMenuItemRepository repository)
    : IQueryHandler<GetMenuItemByIdQuery, Result<GetMenuItemByIdResponse>>
{
    public Result<GetMenuItemByIdResponse> Handle(
        GetMenuItemByIdQuery query, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var item = repository.GetById(query.Id);
        if (item is null)
            return Result<GetMenuItemByIdResponse>.NotFound(
                "MenuItem.NotFound", "Menu item not found.");

        var response = new GetMenuItemByIdResponse(
            item.Id,
            item.Title,
            item.Description,
            item.Price,
            Array.AsReadOnly(item.Ingredients.ToArray()),
            Array.AsReadOnly(item.Allergens.ToArray()));

        return Result<GetMenuItemByIdResponse>.Success(response);
    }
}
