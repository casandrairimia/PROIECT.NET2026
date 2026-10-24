using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Common.Results;
using CampusCanteen.Api.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.CreateDailyMenu;

public sealed class CreateDailyMenuHandler(IDailyMenuRepository repository)
    : ICommandHandler<CreateDailyMenuCommand, Result<CreateDailyMenuResponse>>
{
    public Result<CreateDailyMenuResponse> Handle(
        CreateDailyMenuCommand command, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        DailyMenu menu;
        try
        {
            // Invariantele raman in domeniu; try/catch acopera doar constructorul.
            menu = new DailyMenu(command.Date, command.OrderCutoff);
        }
        catch (ArgumentException ex)
        {
            return Result<CreateDailyMenuResponse>.Validation("DailyMenu.Invalid", ex.Message);
        }

        if (!repository.Add(menu))
            return Result<CreateDailyMenuResponse>.Conflict(
                "DailyMenu.Duplicate", "A daily menu with this ID already exists.");

        return Result<CreateDailyMenuResponse>.Success(new CreateDailyMenuResponse(
            menu.Id,
            menu.Date,
            menu.OrderCutoff,
            menu.IsPublished));
    }
}
