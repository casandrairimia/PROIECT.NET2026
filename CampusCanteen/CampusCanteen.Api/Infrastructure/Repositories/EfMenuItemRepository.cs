using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Infrastructure.Repositories;

public sealed class EfMenuItemRepository(CampusCanteenDbContext db) : IMenuItemRepository
{
    private const int SqliteConstraint = 19;
    private const int SqliteConstraintPrimaryKey = 1555;

    public async Task<Result<bool>> AddAsync(MenuItem item, CancellationToken cancellationToken = default)
    {
        if (item is null)
            return Required();

        if (await ExistsAsync(item.Id, cancellationToken))
            return DuplicateId();

        db.MenuItems.Add(item);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return Result<bool>.Success(true);
        }
        catch (DbUpdateException exception) when (IsDuplicateId(exception))
        {
            // Another writer inserted the same ID between the pre-check and the save.
            db.ChangeTracker.Clear();
            return DuplicateId();
        }
        catch
        {
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<MenuItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // Always return the stored state, never unsaved changes of an instance tracked earlier.
        DetachTracked(id);
        return await db.MenuItems.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<MenuItem>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await db.MenuItems.AsNoTracking().ToListAsync(cancellationToken);

    public async Task<Result<bool>> UpdateAsync(MenuItem item, CancellationToken cancellationToken = default)
    {
        if (item is null)
            return Required();

        if (db.Entry(item).State == EntityState.Detached)
        {
            var stored = await db.MenuItems.FindAsync([item.Id], cancellationToken);
            if (stored is null)
                return NotFound();

            db.Entry(stored).CurrentValues.SetValues(item);
        }
        else if (!await ExistsAsync(item.Id, cancellationToken))
        {
            DetachTracked(item.Id);
            return NotFound();
        }

        return await SaveAsync(cancellationToken);
    }

    public async Task<Result<bool>> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var stored = await db.MenuItems.FindAsync([id], cancellationToken);
        if (stored is null)
            return NotFound();

        db.MenuItems.Remove(stored);
        return await SaveAsync(cancellationToken);
    }

    private async Task<Result<bool>> SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return Result<bool>.Success(true);
        }
        catch (DbUpdateConcurrencyException)
        {
            // MenuItem has no concurrency token, so zero affected rows means the row no longer exists.
            db.ChangeTracker.Clear();
            return NotFound();
        }
        catch
        {
            db.ChangeTracker.Clear();
            throw;
        }
    }

    private Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) =>
        db.MenuItems.AsNoTracking().AnyAsync(item => item.Id == id, cancellationToken);

    private void DetachTracked(Guid id)
    {
        var tracked = db.ChangeTracker.Entries<MenuItem>().FirstOrDefault(entry => entry.Entity.Id == id);
        if (tracked is not null)
            tracked.State = EntityState.Detached;
    }

    private static bool IsDuplicateId(DbUpdateException exception) =>
        exception.InnerException is SqliteException
        {
            SqliteErrorCode: SqliteConstraint,
            SqliteExtendedErrorCode: SqliteConstraintPrimaryKey
        } sqlite
        && sqlite.Message.Contains("MenuItems.Id", StringComparison.Ordinal);

    private static Result<bool> Required() =>
        Result<bool>.Failure(Error.Validation("MenuItem.Required", "MenuItem is required."));

    private static Result<bool> DuplicateId() =>
        Result<bool>.Failure(Error.Conflict("MenuItem.DuplicateId", "MenuItem with this ID already exists."));

    private static Result<bool> NotFound() =>
        Result<bool>.Failure(Error.NotFound("MenuItem.NotFound", "MenuItem not found."));
}
