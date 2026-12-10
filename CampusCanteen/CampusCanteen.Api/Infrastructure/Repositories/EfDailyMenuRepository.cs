using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Infrastructure.Persistence.Configurations;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Infrastructure.Repositories;

public sealed class EfDailyMenuRepository(CampusCanteenDbContext db) : IDailyMenuRepository
{
    private const int SqliteConstraint = 19;
    private const int SqliteConstraintPrimaryKey = 1555;
    private const int SqliteConstraintUnique = 2067;

    public async Task<Result<bool>> AddAsync(DailyMenu menu, CancellationToken cancellationToken = default)
    {
        if (menu is null)
            return Required();

        if (await ExistsAsync(menu.Id, cancellationToken))
            return DuplicateId();

        if (await ExistsOnDateAsync(menu.Date, cancellationToken))
            return DateAlreadyExists();

        // The menu and its entries are inserted by a single SaveChanges transaction.
        db.DailyMenus.Add(menu);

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
        catch (DbUpdateException exception) when (IsDuplicateDate(exception))
        {
            // The unique date index closes the race between the pre-check and the save.
            db.ChangeTracker.Clear();
            return DateAlreadyExists();
        }
        catch
        {
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<DailyMenu?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // Always return the stored state, never unsaved changes of an instance tracked earlier.
        DetachTracked(id);
        return await db.DailyMenus
            .Include(menu => menu.Entries)
            .SingleOrDefaultAsync(menu => menu.Id == id, cancellationToken);
    }

    public Task<bool> ExistsOnDateAsync(DateOnly date, CancellationToken cancellationToken = default) =>
        db.DailyMenus.AsNoTracking().AnyAsync(menu => menu.Date == date, cancellationToken);

    public async Task<IReadOnlyList<DailyMenu>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await db.DailyMenus
            .AsNoTracking()
            .Include(menu => menu.Entries)
            .OrderBy(menu => menu.Date)
            .ToListAsync(cancellationToken);

    public async Task<Result<bool>> UpdateAsync(DailyMenu menu, CancellationToken cancellationToken = default)
    {
        if (menu is null)
            return Required();

        var isDetached = db.Entry(menu).State == EntityState.Detached;
        if (!await ExistsAsync(menu.Id, cancellationToken))
        {
            if (!isDetached)
                DetachTracked(menu.Id);
            return NotFound();
        }

        if (await db.DailyMenus.AsNoTracking()
                .AnyAsync(existing => existing.Id != menu.Id && existing.Date == menu.Date, cancellationToken))
        {
            if (isDetached)
                DetachTracked(menu.Id);
            return DateAlreadyExists();
        }

        if (isDetached && !await AttachDetachedAsync(menu, cancellationToken))
            return NotFound();

        // Tracked menus: EF detects added entries and deletes entries removed from _entries (required FK orphans).
        return await SaveAsync(menu.Id, cancellationToken);
    }

    public async Task<Result<bool>> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var stored = await db.DailyMenus
            .Include(menu => menu.Entries)
            .SingleOrDefaultAsync(menu => menu.Id == id, cancellationToken);

        if (stored is null)
            return NotFound();

        // Entries are deleted with the menu (cascade).
        db.DailyMenus.Remove(stored);
        return await SaveAsync(id, cancellationToken);
    }

    // Attaches a menu instance that this context does not track, using the stored row as original values,
    // so only real differences are written and surviving entries keep their identity, stock and version.
    private async Task<bool> AttachDetachedAsync(DailyMenu menu, CancellationToken cancellationToken)
    {
        DetachTracked(menu.Id);

        var stored = await db.DailyMenus
            .AsNoTracking()
            .Include(storedMenu => storedMenu.Entries)
            .SingleOrDefaultAsync(storedMenu => storedMenu.Id == menu.Id, cancellationToken);

        if (stored is null)
            return false;

        db.DailyMenus.Attach(menu);
        db.Entry(menu).OriginalValues.SetValues(stored);

        var storedEntries = stored.Entries.ToDictionary(entry => entry.Id);

        foreach (var entry in menu.Entries)
        {
            if (storedEntries.Remove(entry.Id, out var storedEntry))
                db.Entry(entry).OriginalValues.SetValues(storedEntry);
            else
                db.Entry(entry).State = EntityState.Added;
        }

        foreach (var removed in storedEntries.Values)
            db.Entry(removed).State = EntityState.Deleted;

        return true;
    }

    private async Task<Result<bool>> SaveAsync(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return Result<bool>.Success(true);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Either the menu was deleted or an entry Version changed after it was loaded.
            db.ChangeTracker.Clear();
            return await ExistsAsync(id, cancellationToken) ? ConcurrencyConflict() : NotFound();
        }
        catch (DbUpdateException exception) when (IsDuplicateDate(exception))
        {
            db.ChangeTracker.Clear();
            return DateAlreadyExists();
        }
        catch
        {
            db.ChangeTracker.Clear();
            throw;
        }
    }

    private Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) =>
        db.DailyMenus.AsNoTracking().AnyAsync(menu => menu.Id == id, cancellationToken);

    private void DetachTracked(Guid id)
    {
        var entries = db.ChangeTracker.Entries<DailyMenuEntry>()
            .Where(entry => Equals(entry.Property(DailyMenuConfiguration.EntriesForeignKey).CurrentValue, id))
            .ToList();

        foreach (var entry in entries)
            entry.State = EntityState.Detached;

        var tracked = db.ChangeTracker.Entries<DailyMenu>().FirstOrDefault(entry => entry.Entity.Id == id);
        if (tracked is not null)
            tracked.State = EntityState.Detached;
    }

    private static bool IsDuplicateId(DbUpdateException exception) =>
        exception.InnerException is SqliteException
        {
            SqliteErrorCode: SqliteConstraint,
            SqliteExtendedErrorCode: SqliteConstraintPrimaryKey
        } sqlite
        && sqlite.Message.Contains("DailyMenus.Id", StringComparison.Ordinal);

    private static bool IsDuplicateDate(DbUpdateException exception) =>
        exception.InnerException is SqliteException
        {
            SqliteErrorCode: SqliteConstraint,
            SqliteExtendedErrorCode: SqliteConstraintUnique
        } sqlite
        && sqlite.Message.Contains("DailyMenus.Date", StringComparison.Ordinal);

    private static Result<bool> Required() =>
        Result<bool>.Failure(Error.Validation("DailyMenu.Required", "DailyMenu is required."));

    private static Result<bool> DuplicateId() =>
        Result<bool>.Failure(Error.Conflict("DailyMenu.DuplicateId", "DailyMenu with this ID already exists."));

    private static Result<bool> DateAlreadyExists() =>
        Result<bool>.Failure(Error.Conflict("DailyMenu.DateAlreadyExists", "A daily menu already exists for the selected date."));

    private static Result<bool> NotFound() =>
        Result<bool>.Failure(Error.NotFound("DailyMenu.NotFound", "DailyMenu not found."));

    // New persistence error: an entry was changed by another writer since this menu was loaded.
    private static Result<bool> ConcurrencyConflict() =>
        Result<bool>.Failure(Error.Conflict("DailyMenu.ConcurrencyConflict",
            "The daily menu was changed by another operation. Reload it and try again."));
}
