using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;

public sealed class GetDailyMenusHandler(IDailyMenuRepository repository)
    : IQueryHandler<GetDailyMenusQuery, Result<GetDailyMenusListResponse>>
{
    public async Task<Result<GetDailyMenusListResponse>> HandleAsync(
        GetDailyMenusQuery query,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var menus = await repository.GetAllAsync(cancellationToken);

        var response = menus
            .Where(menu => query.IncludeDrafts || menu.IsPublished)
            .OrderBy(m => m.Date)
            .Select(m => new GetDailyMenusResponse(
                m.Id,
                m.Date,
                m.OrderCutoff,
                m.IsPublished,
                m.Entries
                    .Select(e => new GetDailyMenusEntryResponse(
                        e.Id,
                        e.MenuItemId,
                        e.InitialStock,
                        e.AvailableStock,
                        e.Version))
                    .ToList()))
            .ToList();

        return Result<GetDailyMenusListResponse>.Success(
            new GetDailyMenusListResponse(Array.AsReadOnly(response.ToArray())));
    }
}
