using CampusCanteen.Api.Features.Waitlist;

namespace CampusCanteen.Api.Tests.Fakes;

public sealed class NullWaitlistNotificationService : WaitlistNotificationService
{
    public NullWaitlistNotificationService() : base(null!, null!, null!)
    {
    }

    public override Task NotifyStockAvailableAsync(Guid dailyMenuEntryId, CancellationToken cancellationToken) =>
        Task.CompletedTask;
}
