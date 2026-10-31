using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Infrastructure.Persistence.Configurations;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Infrastructure.Repositories;

public sealed class EfPickupWindowRepository(CampusCanteenDbContext db) : IPickupWindowRepository
{
    private const int SqliteConstraint = 19;
    private const int SqliteConstraintPrimaryKey = 1555;
    private const int SqliteConstraintUnique = 2067;

    // UTC offsets range from -14:00 to +14:00, so a local date can start or end that far from UTC midnight.
    private static readonly TimeSpan MaxOffset = TimeSpan.FromHours(14);

    public async Task<Result<bool>> AddAsync(PickupWindow window, CancellationToken cancellationToken = default)
    {
        if (window is null)
            return Required();

        if (await db.PickupWindows.AsNoTracking().AnyAsync(stored => stored.Id == window.Id, cancellationToken))
            return DuplicateId();

        var startTicks = window.StartsAt.UtcTicks;
        if (await db.PickupWindows.AsNoTracking()
                .AnyAsync(stored => EF.Property<long>(stored, PickupWindowConfiguration.StartsAtUtcTicks) == startTicks, cancellationToken))
            return DuplicateStart();

        db.PickupWindows.Add(window);
        db.Entry(window).Property(PickupWindowConfiguration.StartsAtUtcTicks).CurrentValue = startTicks;

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return Result<bool>.Success(true);
        }
        catch (DbUpdateException exception) when (IsConstraint(exception, SqliteConstraintPrimaryKey))
        {
            // Another writer inserted the same ID between the pre-check and the save.
            db.ChangeTracker.Clear();
            return DuplicateId();
        }
        catch (DbUpdateException exception) when (IsConstraint(exception, SqliteConstraintUnique))
        {
            // Another writer configured the same start between the pre-check and the save.
            db.ChangeTracker.Clear();
            return DuplicateStart();
        }
        catch
        {
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<PickupWindow?> GetByStartAsync(DateTimeOffset startsAt, CancellationToken cancellationToken = default)
    {
        // Always return the stored state, never unsaved changes of an instance tracked earlier.
        DetachTracked(tracked => tracked.StartsAt == startsAt);

        var startTicks = startsAt.UtcTicks;
        return await db.PickupWindows
            .SingleOrDefaultAsync(
                stored => EF.Property<long>(stored, PickupWindowConfiguration.StartsAtUtcTicks) == startTicks,
                cancellationToken);
    }

    public async Task<IReadOnlyList<PickupWindow>> GetByDateAsync(DateOnly date, CancellationToken cancellationToken = default)
    {
        var fromTicks = (new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero) - MaxOffset).UtcTicks;
        var toTicks = (new DateTimeOffset(date.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero) + MaxOffset).UtcTicks;

        var candidates = await db.PickupWindows
            .AsNoTracking()
            .Where(stored => EF.Property<long>(stored, PickupWindowConfiguration.StartsAtUtcTicks) >= fromTicks
                && EF.Property<long>(stored, PickupWindowConfiguration.StartsAtUtcTicks) < toTicks)
            .OrderBy(stored => EF.Property<long>(stored, PickupWindowConfiguration.StartsAtUtcTicks))
            .ToListAsync(cancellationToken);

        // The local date depends on each window's own offset, which SQLite cannot evaluate.
        return candidates
            .Where(window => DateOnly.FromDateTime(window.StartsAt.DateTime) == date)
            .ToList()
            .AsReadOnly();
    }

    public async Task<Result<bool>> UpdateAsync(PickupWindow window, CancellationToken cancellationToken = default)
    {
        if (window is null)
            return Required();

        if (db.Entry(window).State == EntityState.Detached)
        {
            DetachTracked(tracked => tracked.Id == window.Id);

            var stored = await db.PickupWindows.AsNoTracking()
                .SingleOrDefaultAsync(storedWindow => storedWindow.Id == window.Id, cancellationToken);
            if (stored is null)
                return NotFound();

            // The stored row becomes the original values, so only real differences are written.
            db.PickupWindows.Attach(window);
            db.Entry(window).OriginalValues.SetValues(stored);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return Result<bool>.Success(true);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Either the window was deleted or its Version changed after it was loaded.
            db.ChangeTracker.Clear();
            var exists = await db.PickupWindows.AsNoTracking()
                .AnyAsync(stored => stored.Id == window.Id, cancellationToken);
            return exists ? ConcurrencyConflict() : NotFound();
        }
        catch
        {
            db.ChangeTracker.Clear();
            throw;
        }
    }

    private void DetachTracked(Func<PickupWindow, bool> match)
    {
        var tracked = db.ChangeTracker.Entries<PickupWindow>()
            .Where(entry => match(entry.Entity))
            .ToList();

        foreach (var entry in tracked)
            entry.State = EntityState.Detached;
    }

    private static bool IsConstraint(DbUpdateException exception, int extendedErrorCode) =>
        exception.InnerException is SqliteException
        {
            SqliteErrorCode: SqliteConstraint
        } sqlite
        && sqlite.SqliteExtendedErrorCode == extendedErrorCode
        && sqlite.Message.Contains("PickupWindows.", StringComparison.Ordinal);

    private static Result<bool> Required() =>
        Result<bool>.Failure(Error.Validation("PickupWindow.Required", "PickupWindow is required."));

    private static Result<bool> DuplicateId() =>
        Result<bool>.Failure(Error.Conflict("PickupWindow.DuplicateId", "PickupWindow with this ID already exists."));

    // New persistence error: a window with the same start instant is already configured.
    private static Result<bool> DuplicateStart() =>
        Result<bool>.Failure(Error.Conflict("PickupWindow.DuplicateStart", "A pickup window with this start already exists."));

    private static Result<bool> NotFound() =>
        Result<bool>.Failure(Error.NotFound("PickupWindow.NotFound", "PickupWindow not found."));

    // New persistence error: the window was changed by another operation since it was loaded.
    private static Result<bool> ConcurrencyConflict() =>
        Result<bool>.Failure(Error.Conflict("PickupWindow.ConcurrencyConflict",
            "The pickup window was changed by another operation. Reload it and try again."));
}
