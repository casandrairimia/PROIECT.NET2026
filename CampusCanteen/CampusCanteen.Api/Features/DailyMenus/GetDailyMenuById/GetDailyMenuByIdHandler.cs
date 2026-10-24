using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Results;
using CampusCanteen.Api.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenuById;

public sealed class GetDailyMenuByIdHandler(IDailyMenuRepository repository)
    : IQueryHandler<GetDailyMenuByIdQuery, Result<GetDailyMenuByIdResponse>>
{
    public Result<GetDailyMenuByIdResponse> Handle(
        GetDailyMenuByIdQuery query, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Spre deosebire de GetMenuItemById, acest endpoint respinge Guid.Empty cu 400.
        if (query.Id == Guid.Empty)
            return Result<GetDailyMenuByIdResponse>.Validation(
                "DailyMenu.InvalidId", "Daily menu ID cannot be empty.");

        var menu = repository.GetById(query.Id);
        if (menu is null)
            return Result<GetDailyMenuByIdResponse>.NotFound(
                "DailyMenu.NotFound", "Daily menu not found.");

        var entries = menu.Entries
            .Select(entry => new DailyMenuEntryResponse(
                entry.Id,
                entry.MenuItemId,
                entry.InitialStock,
                entry.AvailableStock,
                entry.Version))
            .ToArray();

        return Result<GetDailyMenuByIdResponse>.Success(new GetDailyMenuByIdResponse(
            menu.Id,
            menu.Date,
            menu.OrderCutoff,
            menu.IsPublished,
            Array.AsReadOnly(entries)));
    }
}
