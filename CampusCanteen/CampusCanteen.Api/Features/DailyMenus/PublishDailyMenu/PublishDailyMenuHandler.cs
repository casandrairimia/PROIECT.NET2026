using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;

public sealed class PublishDailyMenuHandler(IDailyMenuRepository dailyMenu)
    : ICommandHandler<PublishDailyMenuCommand, Result<PublishDailyMenuResponse>>
{
    public async Task<Result<PublishDailyMenuResponse>> HandleAsync(
        PublishDailyMenuCommand command,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var menu = await dailyMenu.GetByIdAsync(command.Id, cancellationToken);
        if (menu is null)
            return Result<PublishDailyMenuResponse>.Failure(
                Error.NotFound("DailyMenu.NotFound", "Daily menu not found"));

        var published = menu.Publish();          // regula de domeniu exis
        if (published.IsFailure)
            return Result<PublishDailyMenuResponse>.Failure(published.Error);

        var saved = await dailyMenu.UpdateAsync(menu, cancellationToken);
        if (saved.IsFailure)
            return Result<PublishDailyMenuResponse>.Failure(saved.Error);

        return Result<PublishDailyMenuResponse>.Success(
            new PublishDailyMenuResponse(menu.Id, menu.Date, menu.IsPublished));
    }
}