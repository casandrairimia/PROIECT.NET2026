using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;

namespace CampusCanteen.Api.Features.DailyMenus.CreateDailyMenu;

public sealed class CreateDailyMenuHandler(IDailyMenuRepository repository)
    : ICommandHandler<CreateDailyMenuCommand, Result<CreateDailyMenuResponse>>
{
    public async Task<Result<CreateDailyMenuResponse>> HandleAsync(
        CreateDailyMenuCommand command,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var created = DailyMenu.Create(command.Date, command.OrderCutoff);
        if (created.IsFailure)
            return Result<CreateDailyMenuResponse>.Failure(created.Error);

        var added = await repository.AddAsync(created.Value, cancellationToken);
        if (added.IsFailure)
        {
            if (added.Error.Code == "DailyMenu.DateAlreadyExists")
                return Result<CreateDailyMenuResponse>.Failure(added.Error);

            if (added.Error.Type == ErrorType.Conflict)
                return Result<CreateDailyMenuResponse>.Failure(
                    Error.Conflict("DailyMenu.AlreadyExists", "A daily menu with this ID already exists."));

            return Result<CreateDailyMenuResponse>.Failure(added.Error);
        }

        return Result<CreateDailyMenuResponse>.Success(new CreateDailyMenuResponse(
            created.Value.Id,
            created.Value.Date,
            created.Value.OrderCutoff,
            created.Value.IsPublished));
    }
}
