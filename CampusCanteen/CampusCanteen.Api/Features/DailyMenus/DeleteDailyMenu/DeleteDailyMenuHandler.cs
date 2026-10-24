using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Results;
using CampusCanteen.Api.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.DeleteDailyMenu;

public sealed class DeleteDailyMenuHandler(IDailyMenuRepository repository)
    : ICommandHandler<DeleteDailyMenuCommand, Result<bool>>
{
    public Result<bool> Handle(
        DeleteDailyMenuCommand command, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return repository.Delete(command.Id)
            ? Result<bool>.Success(true)
            : Result<bool>.NotFound("DailyMenu.NotFound", "Daily menu not found.");
    }
}
