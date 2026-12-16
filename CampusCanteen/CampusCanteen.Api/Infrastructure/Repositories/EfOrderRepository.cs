using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Infrastructure.Repositories;

public sealed class EfOrderRepository(CampusCanteenDbContext db)
    : IOrderRepository
{
    public async Task<Result<bool>> SaveAsync(
        Order order,
        DailyMenu menu,
        PickupWindow pickupWindow,
        OrderIdempotencyKey? idempotencyKey = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Keep the original versions loaded before reservations. Reattaching detached
            // instances with fresh versions would allow stale stock to overwrite newer stock.
            if (db.Entry(menu).State == EntityState.Detached
                || db.Entry(pickupWindow).State == EntityState.Detached
                || menu.Entries.Any(entry => db.Entry(entry).State == EntityState.Detached))
            {
                DiscardChanges();
                return Result<bool>.Failure(Error.Validation(
                    "Order.UntrackedReservations",
                    "Load the menu and pickup window in the same unit of work before saving."));
            }

            // EF writes the new order, lines, stock and booking in one transaction.
            // Version concurrency tokens on stock and window updates prevent overselling.
            if (idempotencyKey is not null) db.OrderIdempotencyKeys.Add(idempotencyKey);
            db.Orders.Add(order);
            await db.SaveChangesAsync(cancellationToken);
            return Result<bool>.Success(true);
        }
        catch (DbUpdateConcurrencyException)
        {
            DiscardChanges();
            return Result<bool>.Failure(Error.Conflict(
                "Order.ConcurrencyConflict",
                "Stock or pickup availability changed. Reload and try again."));
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqliteException { SqliteErrorCode: 19 })
        {
            DiscardChanges();
            return Result<bool>.Failure(Error.Conflict(
                "Order.PersistenceConflict",
                "The order conflicts with the current stored data. Reload and try again."));
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqliteException { SqliteErrorCode: 5 or 6 })
        {
            DiscardChanges();
            return Result<bool>.Failure(Error.Conflict(
                "Order.DatabaseBusy", "Another order is being saved. Please try again."));
        }
        catch
        {
            DiscardChanges();
            throw;
        }
    }

    public async Task<Result<Order?>> GetByIdAsync(Guid orderId,
        CancellationToken cancellationToken = default)
    {
        return await db.Orders
            .AsNoTracking()
            .Include(order => order.Lines)
            .Include(order => order.PickupWindow)
            .SingleOrDefaultAsync(
                order => order.Id == orderId,
                cancellationToken);
    }

    public async Task<Result<(IReadOnlyList<Order> Orders, int TotalCount)>> GetOrdersByStudentIdAsync(
        Guid studentId, OrderStatus? status, int page, int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = db.Orders
            .AsNoTracking()
            .Where(order => order.StudentId == studentId);

        if (status.HasValue)
            query = query.Where(order => order.Status == status.Value);

        var totalCount = await query.CountAsync(cancellationToken);

        var orders = await query
            .Include(order => order.Lines)
            .Include(order => order.PickupWindow)
            .OrderByDescending(order => order.PlacedAt)
            .ThenByDescending(order => order.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        
        return Result<(IReadOnlyList<Order> Orders, int TotalCount)>.Success((orders, totalCount));
    }

    public async Task<IReadOnlyDictionary<Guid, OrderedMenuItem>> GetOrderedMenuItemsAsync(
        Guid[] entryIds, CancellationToken cancellationToken)
    {
        var items = from entry in db.Set<DailyMenuEntry>()
                    join item in db.MenuItems on entry.MenuItemId equals item.Id
                    where entryIds.Contains(entry.Id)
                    select new { EntryId = entry.Id, MenuItem = new OrderedMenuItem(item.Id, item.Title) };

        return await items.ToDictionaryAsync(row => row.EntryId, row => row.MenuItem, cancellationToken);
    }

    public void DiscardChanges() => db.ChangeTracker.Clear();

    public async Task<Result<Order?>> GetByIdForUpdateAsync(
        Guid orderId,
        CancellationToken cancellationToken = default)
    {
        var order = await db.Orders
            .Include(order => order.Lines)
            .Include(order => order.PickupWindow)
            .SingleOrDefaultAsync(
                order => order.Id == orderId,
                cancellationToken);

        return Result<Order?>.Success(order);
    }

    public async Task<Result<Order?>> GetByPickupCodeAsync(string pickupCode, bool forUpdate = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Order> query = db.Orders
            .Include(order => order.Lines)
            .Include(order => order.PickupWindow);
        if (!forUpdate) query = query.AsNoTracking();
        var order = await query.SingleOrDefaultAsync(order => order.PickupCode == pickupCode, cancellationToken);
        return Result<Order?>.Success(order);
    }

    public async Task<Result<bool>> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return Result<bool>.Success(true);
        }
        catch (DbUpdateConcurrencyException)
        {
            DiscardChanges();

            return Result<bool>.Failure(Error.Conflict(
                "Order.ConcurrencyConflict",
                "Datele comenzii sau stocul s-au modificat. Reîncearcă."));
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqliteException
                { SqliteErrorCode: 5 or 6 or 19 })
        {
            DiscardChanges();

            return Result<bool>.Failure(Error.Conflict(
                "Order.PersistenceConflict",
                "Modificările nu au putut fi salvate. Reîncearcă."));
        }
        catch
        {
            DiscardChanges();
            throw;
        }
    }
    public Task<OrderIdempotencyKey?> GetIdempotencyKeyAsync(Guid studentId, string key,
    CancellationToken ct = default) =>
    db.OrderIdempotencyKeys.AsNoTracking()
        .SingleOrDefaultAsync(k => k.StudentId == studentId && k.Key == key, ct);
}
