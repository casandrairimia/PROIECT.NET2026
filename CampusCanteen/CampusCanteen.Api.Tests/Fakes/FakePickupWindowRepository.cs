using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.Orders;

namespace CampusCanteen.Api.Tests.Fakes;

public sealed class FakePickupWindowRepository : IPickupWindowRepository
{
    private readonly List<PickupWindow> _windows = [];

    public FakePickupWindowRepository(params PickupWindow[] windows)
    {
        _windows.AddRange(windows);
    }

    public Error? AddFailure { get; init; }
    public Error? UpdateFailure { get; init; }

    public IReadOnlyCollection<PickupWindow> Windows => _windows.AsReadOnly();

    public Task<Result<bool>> AddAsync(PickupWindow window, CancellationToken cancellationToken = default)
    {
        if (AddFailure is not null)
            return Task.FromResult(Result<bool>.Failure(AddFailure));

        _windows.Add(window);
        return Task.FromResult(Result<bool>.Success(true));
    }

    public Task<PickupWindow?> GetByStartAsync(DateTimeOffset startsAt, CancellationToken cancellationToken = default) =>
        Task.FromResult(_windows.SingleOrDefault(window => window.StartsAt == startsAt));

    public Task<IReadOnlyList<PickupWindow>> GetByDateAsync(DateOnly date, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<PickupWindow>>(
            _windows.Where(window => DateOnly.FromDateTime(window.StartsAt.DateTime) == date).ToList());

    public Task<Result<bool>> UpdateAsync(PickupWindow window, CancellationToken cancellationToken = default)
    {
        if (UpdateFailure is not null)
            return Task.FromResult(Result<bool>.Failure(UpdateFailure));

        return Task.FromResult(Result<bool>.Success(true));
    }
}
