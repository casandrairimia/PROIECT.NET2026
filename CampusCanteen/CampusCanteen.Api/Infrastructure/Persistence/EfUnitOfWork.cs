using CampusCanteen.Api.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Infrastructure.Persistence;

public sealed class EfUnitOfWork(CampusCanteenDbContext db) : IUnitOfWork
{
    public async Task<Result<Unit>> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return Result<Unit>.Success(Unit.Value);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            return Result<Unit>.Failure(Error.Conflict(
                "Persistence.ConcurrencyConflict", "Datele au fost modificate între timp. Încearcă din nou."));
        }
    }
}
