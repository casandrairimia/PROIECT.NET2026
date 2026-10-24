using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Results;
using CampusCanteen.Api.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.GetMenuItems;

public sealed class GetMenuItemsHandler(IMenuItemRepository repository)
    : IQueryHandler<GetMenuItemsQuery, Result<IReadOnlyList<GetMenuItemsResponse>>>
{
    public Result<IReadOnlyList<GetMenuItemsResponse>> Handle(
        GetMenuItemsQuery query, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Snapshot proiectat; aceeasi ordonare ca inainte de refactorizare.
        var items = repository.GetAll()
            .OrderBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(item => new GetMenuItemsResponse(
                item.Id,
                item.Name,
                item.Description,
                item.Price))
            .ToArray();

        return Result<IReadOnlyList<GetMenuItemsResponse>>.Success(Array.AsReadOnly(items));
    }
}
