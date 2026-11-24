using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.Notifications;

namespace CampusCanteen.Api.Features.Notifications.MarkNotificationRead;

public sealed class MarkNotificationReadHandler(INotificationRepository repository, TimeProvider timeProvider)
    : ICommandHandler<MarkNotificationReadCommand, Result<bool>>
{
    public async Task<Result<bool>> HandleAsync(MarkNotificationReadCommand command, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (command.Id == Guid.Empty)
            return Result<bool>.Failure(Error.Validation("Notification.EmptyId", "Notification ID is required."));

        return await repository.MarkReadAsync(command.StudentId, command.Id, timeProvider.GetUtcNow(), cancellationToken);
    }
}
