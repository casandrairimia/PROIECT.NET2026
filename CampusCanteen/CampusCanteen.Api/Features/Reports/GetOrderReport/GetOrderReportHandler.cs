using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Features.Reports.GetOrderReport;

public sealed class GetOrderReportHandler(CampusCanteenDbContext db)
    : IQueryHandler<GetOrderReportQuery, Result<OrderReportData>>
{
    public async Task<Result<OrderReportData>> HandleAsync(
        GetOrderReportQuery query,
        CancellationToken cancellationToken = default)
    {
        if (query.From == default || query.To == default || query.From > query.To)
        {
            return Result<OrderReportData>.Failure(
                Error.Validation("Report.InvalidPeriod", "The report period is invalid."));
        }

        var orders = await db.Orders
            .AsNoTracking()
            .Where(order => order.MenuDate >= query.From && order.MenuDate <= query.To)
            .Select(order => new
            {
                order.MenuDate,
                order.Status,
                order.TotalPrice,
                Lines = order.Lines.Select(line => new
                {
                    line.DailyMenuEntryId,
                    line.Quantity
                }).ToList()
            })
            .ToListAsync(cancellationToken);

        var entryIds = orders
            .SelectMany(order => order.Lines)
            .Select(line => line.DailyMenuEntryId)
            .Distinct()
            .ToArray();

        var entries = await db.Set<DailyMenuEntry>()
            .AsNoTracking()
            .Where(entry => entryIds.Contains(entry.Id))
            .Join(
                db.MenuItems.AsNoTracking(),
                entry => entry.MenuItemId,
                item => item.Id,
                (entry, item) => new
                {
                    EntryId = entry.Id,
                    MenuItemId = item.Id,
                    item.Title
                })
            .ToDictionaryAsync(
                entry => entry.EntryId,
                entry => new { entry.MenuItemId, entry.Title },
                cancellationToken);

        var reportOrders = orders
            .Select(order => new OrderReportOrderData(
                order.MenuDate,
                order.Status,
                order.TotalPrice,
                order.Lines
                    .Select(line =>
                    {
                        var item = entries[line.DailyMenuEntryId];

                        return new OrderReportLineData(
                            item.MenuItemId,
                            item.Title,
                            line.Quantity);
                    })
                    .ToArray()))
            .ToArray();

        var report = OrderReportCalculator.Calculate(
            query.From,
            query.To,
            reportOrders);

        return Result<OrderReportData>.Success(report);
    }
}