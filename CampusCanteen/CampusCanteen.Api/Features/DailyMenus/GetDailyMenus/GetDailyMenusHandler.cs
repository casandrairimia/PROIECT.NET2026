using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Results;
using CampusCanteen.Api.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;

public sealed class GetDailyMenusHandler(IDailyMenuRepository repository)
    : IQueryHandler<GetDailyMenusQuery, Result<IReadOnlyList<GetDailyMenusResponse>>>
{
    public Result<IReadOnlyList<GetDailyMenusResponse>> Handle(
        GetDailyMenusQuery query, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Ordinea vine din repository (nemodificata); lista goala este succes.
        var menus = repository.GetAll()
            .Select(menu => new GetDailyMenusResponse(
                menu.Id,
                menu.Date,
                menu.OrderCutoff,
                menu.IsPublished,
                Array.AsReadOnly(menu.Entries
                    .Select(entry => new GetDailyMenusEntryResponse(
                        entry.Id,
                        entry.MenuItemId,
                        entry.InitialStock,
                        entry.AvailableStock,
                        entry.Version))
                    .ToArray())))
            .ToArray();

        return Result<IReadOnlyList<GetDailyMenusResponse>>.Success(Array.AsReadOnly(menus));
    }
}
