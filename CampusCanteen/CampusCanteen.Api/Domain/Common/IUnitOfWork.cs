namespace CampusCanteen.Api.Domain.Common;

// Saves every change tracked in the current request as one transaction.
public interface IUnitOfWork
{
    Task<Result<Unit>> SaveChangesAsync(CancellationToken cancellationToken = default);
}
