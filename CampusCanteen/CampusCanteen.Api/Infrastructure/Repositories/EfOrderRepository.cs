using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Infrastructure.Repositories;

public sealed class EfOrderRepository(CampusCanteenDbContext db) : IOrderRepository
{
    private const int SqliteConstraint = 19;
    private const int SqliteConstraintPrimaryKey = 1555;

    public async Task<Result<bool>> AddAsync(Order order, CancellationToken cancellationToken = default)
    {
        if (order is null)
            return Required();

        if (await db.Orders.AsNoTracking().AnyAsync(stored => stored.Id == order.Id, cancellationToken))
            return DuplicateId();

        db.Orders.Add(order);

        try
        {
            // Saves the order and any tracked stock/window reservations in this context together.
            await db.SaveChangesAsync(cancellationToken);
            return Result<bool>.Success(true);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            return ConcurrencyConflict();
        }
        catch (DbUpdateException exception) when (IsDuplicateId(exception))
        {
            db.ChangeTracker.Clear();
            return DuplicateId();
        }
        catch
        {
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        DetachTracked(id);

        return await db.Orders
            .Include(order => order.Lines)
            .Include(order => order.PickupWindow)
            .SingleOrDefaultAsync(order => order.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Order>> GetByStudentIdAsync(
        Guid studentId,
        CancellationToken cancellationToken = default)
    {
        var orders = await db.Orders
            .AsNoTracking()
            .Where(order => order.StudentId == studentId)
            .Include(order => order.Lines)
            .Include(order => order.PickupWindow)
            .ToListAsync(cancellationToken);

        return orders
            .OrderByDescending(order => order.PlacedAt)
            .ThenBy(order => order.Id)
            .ToList()
            .AsReadOnly();
    }

    public async Task<IReadOnlyList<Order>> GetByPickupWindowIdAsync(
        Guid pickupWindowId,
        CancellationToken cancellationToken = default)
    {
        var orders = await db.Orders
            .AsNoTracking()
            .Where(order => EF.Property<Guid>(order, "PickupWindowId") == pickupWindowId)
            .Include(order => order.Lines)
            .Include(order => order.PickupWindow)
            .ToListAsync(cancellationToken);

        return orders
            .OrderBy(order => order.PlacedAt)
            .ThenBy(order => order.Id)
            .ToList()
            .AsReadOnly();
    }

    public async Task<Result<bool>> UpdateAsync(Order order, CancellationToken cancellationToken = default)
    {
        if (order is null)
            return Required();

        if (db.Entry(order).State == EntityState.Detached)
        {
            var stored = await db.Orders
                .AsNoTracking()
                .Include(existing => existing.Lines)
                .Include(existing => existing.PickupWindow)
                .SingleOrDefaultAsync(existing => existing.Id == order.Id, cancellationToken);
            if (stored is null)
                return NotFound();

            db.Orders.Attach(order);
            db.Entry(order).OriginalValues.SetValues(stored);
            db.Entry(order.PickupWindow).OriginalValues.SetValues(stored.PickupWindow);

            var storedLines = stored.Lines.ToDictionary(line => line.Id);
            foreach (var line in order.Lines)
            {
                if (storedLines.TryGetValue(line.Id, out var storedLine))
                    db.Entry(line).OriginalValues.SetValues(storedLine);
            }
        }

        return await SaveAsync(order, cancellationToken);
    }

    private void DetachTracked(Guid id)
    {
        var tracked = db.ChangeTracker.Entries<Order>()
            .FirstOrDefault(entry => entry.Entity.Id == id);
        if (tracked is not null)
            tracked.State = EntityState.Detached;
    }

    private async Task<Result<bool>> SaveAsync(Order order, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return Result<bool>.Success(true);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            return await db.Orders.AsNoTracking()
                .AnyAsync(stored => stored.Id == order.Id, cancellationToken)
                ? ConcurrencyConflict()
                : NotFound();
        }
        catch
        {
            db.ChangeTracker.Clear();
            throw;
        }
    }

    private static bool IsDuplicateId(DbUpdateException exception) =>
        exception.InnerException is SqliteException
        {
            SqliteErrorCode: SqliteConstraint,
            SqliteExtendedErrorCode: SqliteConstraintPrimaryKey
        } sqlite
        && sqlite.Message.Contains("Orders.Id", StringComparison.Ordinal);

    private static Result<bool> Required() =>
        Result<bool>.Failure(Error.Validation("Order.Required", "Order is required."));

    private static Result<bool> DuplicateId() =>
        Result<bool>.Failure(Error.Conflict("Order.DuplicateId", "Order with this ID already exists."));

    private static Result<bool> NotFound() =>
        Result<bool>.Failure(Error.NotFound("Order.NotFound", "Order not found."));

    private static Result<bool> ConcurrencyConflict() =>
        Result<bool>.Failure(Error.Conflict(
            "Order.ConcurrencyConflict",
            "The order, menu stock, or pickup window changed during the operation. Reload and try again."));
}
