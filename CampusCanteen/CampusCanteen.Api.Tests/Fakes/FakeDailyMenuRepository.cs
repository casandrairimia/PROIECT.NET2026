using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;

namespace CampusCanteen.Api.Tests.Fakes;

public sealed class FakeDailyMenuRepository : IDailyMenuRepository
{
    private readonly Dictionary<Guid, DailyMenu> _menus = new();

    public FakeDailyMenuRepository(params DailyMenu[] menus)
    {
        foreach (var menu in menus)
            _menus.Add(menu.Id, menu);
    }

    public Error? AddFailure { get; init; }
    public Error? UpdateFailure { get; init; }
    public Error? DeleteFailure { get; init; }

    public IReadOnlyCollection<DailyMenu> Menus => _menus.Values;

    public Task<Result<bool>> AddAsync(DailyMenu menu, CancellationToken cancellationToken = default)
    {
        if (AddFailure is not null)
            return Task.FromResult(Result<bool>.Failure(AddFailure));

        if (_menus.ContainsKey(menu.Id))
            return Task.FromResult(Result<bool>.Failure(Error.Conflict("DailyMenu.Duplicate", "Daily menu already exists.")));

        if (_menus.Values.Any(existing => existing.Date == menu.Date))
            return Task.FromResult(Result<bool>.Failure(Error.Conflict(
                "DailyMenu.DateAlreadyExists", "A daily menu already exists for the selected date.")));

        _menus.Add(menu.Id, menu);

        return Task.FromResult(Result<bool>.Success(true));
    }

    public Task<DailyMenu?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_menus.GetValueOrDefault(id));

    public Task<bool> ExistsOnDateAsync(DateOnly date, CancellationToken cancellationToken = default) =>
        Task.FromResult(_menus.Values.Any(menu => menu.Date == date));

    public Task<IReadOnlyList<DailyMenu>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<DailyMenu>>(_menus.Values.ToList());

    public Task<Result<bool>> UpdateAsync(DailyMenu menu, CancellationToken cancellationToken = default)
    {
        if (UpdateFailure is not null)
            return Task.FromResult(Result<bool>.Failure(UpdateFailure));

        if (!_menus.ContainsKey(menu.Id))
            return Task.FromResult(Result<bool>.Failure(Error.NotFound("DailyMenu.NotFound", "Daily menu not found.")));

        if (_menus.Values.Any(existing => existing.Id != menu.Id && existing.Date == menu.Date))
            return Task.FromResult(Result<bool>.Failure(Error.Conflict(
                "DailyMenu.DateAlreadyExists", "A daily menu already exists for the selected date.")));

        _menus[menu.Id] = menu;
        return Task.FromResult(Result<bool>.Success(true));
    }

    public Task<Result<bool>> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (DeleteFailure is not null)
            return Task.FromResult(Result<bool>.Failure(DeleteFailure));

        if (!_menus.Remove(id))
            return Task.FromResult(Result<bool>.Failure(Error.NotFound("DailyMenu.NotFound", "Daily menu not found.")));

        return Task.FromResult(Result<bool>.Success(true));
    }
}
