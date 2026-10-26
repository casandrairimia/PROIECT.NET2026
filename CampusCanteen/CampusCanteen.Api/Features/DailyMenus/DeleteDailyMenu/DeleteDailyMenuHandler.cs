using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.DeleteDailyMenu;

public sealed class DeleteDailyMenuHandler(IDailyMenuRepository repository)
    : ICommandHandler<DeleteDailyMenuCommand, Result<bool>>
{
    public async Task<Result<bool>> HandleAsync(
        DeleteDailyMenuCommand command,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var menu = await repository.GetByIdAsync(command.Id, cancellationToken);
        if (menu is null)
            return Result<bool>.Failure(
                Error.NotFound("DailyMenu.NotFound", "Daily menu not found."));

        var deleted = await repository.DeleteAsync(command.Id, cancellationToken);
        if (deleted.IsFailure)
            return deleted;

        return Result<bool>.Success(true);
    }
}
