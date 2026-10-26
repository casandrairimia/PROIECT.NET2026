using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.GetMenuItems;

public sealed class GetMenuItemsHandler(IMenuItemRepository repository)
    : IQueryHandler<GetMenuItemsQuery, Result<GetMenuItemsListResponse>>
{
    public async Task<Result<GetMenuItemsListResponse>> HandleAsync(
        GetMenuItemsQuery query,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var items = await repository.GetAllAsync(cancellationToken);

        var response = items
            .OrderBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(item => new GetMenuItemsResponse(
                item.Id,
                item.Name,
                item.Description,
                item.Price))
            .ToList();

        return Result<GetMenuItemsListResponse>.Success(
            new GetMenuItemsListResponse(Array.AsReadOnly(response.ToArray())));
    }
}
