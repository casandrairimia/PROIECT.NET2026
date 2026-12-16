using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenuById;

public sealed class GetDailyMenuByIdHandler(IDailyMenuRepository repository)
    : IQueryHandler<GetDailyMenuByIdQuery, Result<GetDailyMenuByIdResponse>>
{
    public async Task<Result<GetDailyMenuByIdResponse>> HandleAsync(
        GetDailyMenuByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (query.Id == Guid.Empty)
            return Result<GetDailyMenuByIdResponse>.Failure(
                Error.Validation("DailyMenu.EmptyId", "Daily menu ID cannot be empty."));

        var menu = await repository.GetByIdAsync(query.Id, cancellationToken);
        if (menu is null || (!menu.IsPublished && !query.IncludeDrafts))
            return Result<GetDailyMenuByIdResponse>.Failure(
                Error.NotFound("DailyMenu.NotFound", "Daily menu not found."));

        var entries = menu.Entries
            .Select(e => new DailyMenuEntryResponse(
                e.Id,
                e.MenuItemId,
                e.InitialStock,
                e.AvailableStock,
                e.Version))
            .ToList();

        return Result<GetDailyMenuByIdResponse>.Success(new GetDailyMenuByIdResponse(
            menu.Id,
            menu.Date,
            menu.OrderCutoff,
            menu.IsPublished,
            Array.AsReadOnly(entries.ToArray())));
    }
}
