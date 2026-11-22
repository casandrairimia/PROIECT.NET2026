using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Features.Reports.GetDailyReport;

public sealed class GetDailyReportHandler(
    CampusCanteenDbContext db)
    : IQueryHandler<
        GetDailyReportQuery,
        Result<GetDailyReportResponse>>
{
    public async Task<Result<GetDailyReportResponse>>
        HandleAsync(
            GetDailyReportQuery query,
            CancellationToken cancellationToken = default)
    {
        if (query.From == default ||
            query.To == default ||
            query.From > query.To)
        {
            return Result<GetDailyReportResponse>.Failure(
                Error.Validation(
                    "Report.InvalidPeriod",
                    "The report period is invalid."));
        }

        if (query.MenuItemId == Guid.Empty)
        {
            return Result<GetDailyReportResponse>.Failure(
                Error.Validation(
                    "Report.InvalidMenuItemId",
                    "Menu item ID must not be empty."));
        }

        // Find dishes offered on published menus.
        
        // These define the valid dish/date observations.
        // A dish offered with zero orders must still
        // appear in the report.

        var offered = await db.DailyMenus
            .AsNoTracking()
            .Where(menu =>
                menu.IsPublished &&
                menu.Date >= query.From &&
                menu.Date <= query.To)
            .SelectMany(
                menu => menu.Entries,
                (menu, entry) => new
                {
                    menu.Date,
                    entry.MenuItemId
                })
            .Join(
                db.MenuItems.AsNoTracking(),
                offer => offer.MenuItemId,
                item => item.Id,
                (offer, item) => new
                {
                    offer.Date,
                    offer.MenuItemId,
                    MenuItemName = item.Title
                })
            .Where(offer =>
                query.MenuItemId == null ||
                offer.MenuItemId == query.MenuItemId)
            .ToListAsync(cancellationToken);

        // Find quantities from non-cancelled orders.
        //
        // Group by:
        //   - order's menu date
        //   - dish identifier
        //
        // SQL handles the aggregation without loading
        // complete Order entities into memory.

        var sold = await db.Orders
            .AsNoTracking()
            .Where(order =>
                order.MenuDate >= query.From &&
                order.MenuDate <= query.To &&
                order.Status != OrderStatus.Cancelled)
            .SelectMany(
                order => order.Lines,
                (order, line) => new
                {
                    order.MenuDate,
                    line.DailyMenuEntryId,
                    line.Quantity
                })
            .Join(
                db.Set<DailyMenuEntry>().AsNoTracking(),
                sale => sale.DailyMenuEntryId,
                entry => entry.Id,
                (sale, entry) => new
                {
                    sale.MenuDate,
                    entry.MenuItemId,
                    sale.Quantity
                })
            .Where(sale =>
                query.MenuItemId == null ||
                sale.MenuItemId == query.MenuItemId)
            .GroupBy(sale => new
            {
                sale.MenuDate,
                sale.MenuItemId
            })
            .Select(group => new
            {
                Date = group.Key.MenuDate,
                group.Key.MenuItemId,
                PortionsSold = group.Sum(
                    sale => (long)sale.Quantity)
            })
            .ToListAsync(cancellationToken);

        // Create an efficient lookup.
        //
        // Key: (Date, MenuItemId)
        // Value: Total portions sold

        var soldByDateAndItem = sold.ToDictionary(
            row => (row.Date, row.MenuItemId),
            row => row.PortionsSold);

        // Combine offered dishes with actual sales.
        //
        // If an offered dish has no matching orders,
        // GetValueOrDefault returns 0.
        //
        // Dishes not offered are not included.

        var rows = offered
            .GroupBy(offer => new
            {
                offer.Date,
                offer.MenuItemId
            })
            .Select(group => group.First())
            .Select(offer => new DailyDemandDto(
                offer.Date,
                offer.MenuItemId,
                offer.MenuItemName,
                soldByDateAndItem.GetValueOrDefault(
                    (offer.Date, offer.MenuItemId)),
                IsSynthetic: false))
            .OrderBy(row => row.Date)
            .ThenBy(
                row => row.MenuItemName,
                StringComparer.OrdinalIgnoreCase)
            .ThenBy(row => row.MenuItemId)
            .ToArray();

        // STEP 6: Return the result.

        return Result<GetDailyReportResponse>.Success(
            new GetDailyReportResponse(
                query.From,
                query.To,
                rows));
    }
}