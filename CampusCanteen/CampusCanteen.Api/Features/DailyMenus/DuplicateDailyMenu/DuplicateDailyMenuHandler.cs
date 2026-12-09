using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenuById;

namespace CampusCanteen.Api.Features.DailyMenus.DuplicateDailyMenu;

public sealed class DuplicateDailyMenuHandler(IDailyMenuRepository repository)
    : ICommandHandler<DuplicateDailyMenuCommand, Result<GetDailyMenuByIdResponse>>
{
    public async Task<Result<GetDailyMenuByIdResponse>> HandleAsync(
        DuplicateDailyMenuCommand command,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (command.SourceMenuId == Guid.Empty)
            return Result<GetDailyMenuByIdResponse>.Failure(
                Error.Validation("DailyMenu.EmptyId", "Daily menu ID cannot be empty."));

        var source = await repository.GetByIdAsync(
            command.SourceMenuId,
            cancellationToken);

        if (source is null)
            return Result<GetDailyMenuByIdResponse>.Failure(
                Error.NotFound("DailyMenu.NotFound", "Daily menu not found."));

        if (command.Date == default)
            return Result<GetDailyMenuByIdResponse>.Failure(
                Error.Validation("DailyMenu.InvalidDate", "A valid date is required."));

        if (await repository.ExistsOnDateAsync(command.Date, cancellationToken))
            return Result<GetDailyMenuByIdResponse>.Failure(
                Error.Conflict(
                    "DailyMenu.DateAlreadyExists",
                    "A daily menu already exists for the selected date."));

        var created = DailyMenu.Create(command.Date, source.OrderCutoff);
        if (created.IsFailure)
            return Result<GetDailyMenuByIdResponse>.Failure(created.Error);

        foreach (var sourceEntry in source.Entries)
        {
            var entry = DailyMenuEntry.Create(
                sourceEntry.MenuItemId,
                sourceEntry.InitialStock);

            if (entry.IsFailure)
                return Result<GetDailyMenuByIdResponse>.Failure(entry.Error);

            var addedEntry = created.Value.AddEntry(entry.Value);
            if (addedEntry.IsFailure)
                return Result<GetDailyMenuByIdResponse>.Failure(addedEntry.Error);
        }

        var saved = await repository.AddAsync(created.Value, cancellationToken);
        if (saved.IsFailure)
            return Result<GetDailyMenuByIdResponse>.Failure(saved.Error);

        var entries = created.Value.Entries
            .Select(entry => new DailyMenuEntryResponse(
                entry.Id,
                entry.MenuItemId,
                entry.InitialStock,
                entry.AvailableStock,
                entry.Version))
            .ToArray();

        return Result<GetDailyMenuByIdResponse>.Success(
            new GetDailyMenuByIdResponse(
                created.Value.Id,
                created.Value.Date,
                created.Value.OrderCutoff,
                created.Value.IsPublished,
                Array.AsReadOnly(entries)));
    }
}
