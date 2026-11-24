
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
    private static readonly HashSet<string> AllowedScenarios =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "realistic",
            "noise",
            "trend",
            "shock"
        };

    public async Task<Result<GetDailyReportResponse>> HandleAsync(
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

        // Default to real data if the source
        // parameter was not provided.

        string source = query.Source is null
            ? "real"
            : query.Source.Trim().ToLowerInvariant();

        string? scenario = query.Scenario?
            .Trim()
            .ToLowerInvariant();

        if (source is not ("real" or "synthetic"))
        {
            return Result<GetDailyReportResponse>.Failure(
                Error.Validation(
                    "Report.InvalidSource",
                    "Source must be 'real' or 'synthetic'."));
        }

        if (source == "synthetic")
        {
            if (string.IsNullOrWhiteSpace(scenario))
            {
                return Result<GetDailyReportResponse>.Failure(
                    Error.Validation(
                        "Report.MissingScenario",
                        "Scenario is required for synthetic data."));
            }

            if (!AllowedScenarios.Contains(scenario))
            {
                return Result<GetDailyReportResponse>.Failure(
                    Error.Validation(
                        "Report.InvalidScenario",
                        "Scenario must be realistic, noise, trend or shock."));
            }
        }
        else if (scenario is not null)
        {
            return Result<GetDailyReportResponse>.Failure(
                Error.Validation(
                    "Report.UnexpectedScenario",
                    "Scenario can only be used with synthetic data."));
        }
        
        IReadOnlyList<DailyDemandDto> rows;

        if (source == "synthetic")
        {
            rows = await GetSyntheticRowsAsync(
                query.From,
                query.To,
                query.MenuItemId,
                scenario!,
                cancellationToken);
        }
        else
        {
            rows = await GetRealRowsAsync(
                query.From,
                query.To,
                query.MenuItemId,
                cancellationToken);
        }

        return Result<GetDailyReportResponse>.Success(
            new GetDailyReportResponse(
                query.From,
                query.To,
                rows,
                Source: source,
                Scenario: source == "synthetic"
                    ? scenario
                    : null));
    }

    private async Task<IReadOnlyList<DailyDemandDto>>
        GetSyntheticRowsAsync(
            DateOnly from,
            DateOnly to,
            Guid? menuItemId,
            string scenario,
            CancellationToken cancellationToken)
    {
        // Read only observations belonging to the
        // requested synthetic scenario.
        // No operational orders or menus are loaded.

        return await db.SyntheticDemandObservations
            .AsNoTracking()
            .Where(row =>
                row.Scenario == scenario &&
                row.Date >= from &&
                row.Date <= to)
            .Where(row =>
                menuItemId == null ||
                row.MenuItemId == menuItemId)
            .OrderBy(row => row.Date)
            .ThenBy(row => row.MenuItemName)
            .ThenBy(row => row.MenuItemId)
            .Select(row => new DailyDemandDto(
                row.Date,
                row.MenuItemId,
                row.MenuItemName,
                (long)row.PortionsSold,
                true))
            .ToArrayAsync(cancellationToken);
    }
    
    private async Task<IReadOnlyList<DailyDemandDto>>
        GetRealRowsAsync(
            DateOnly from,
            DateOnly to,
            Guid? menuItemId,
            CancellationToken cancellationToken)
    {
        // Find dishes offered on published menus.
        // Offered but never ordered => 0 portions.
        // Not offered => no observation.

        var offered = await db.DailyMenus
            .AsNoTracking()
            .Where(menu =>
                menu.IsPublished &&
                menu.Date >= from &&
                menu.Date <= to)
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
                menuItemId == null ||
                offer.MenuItemId == menuItemId)
            .ToListAsync(cancellationToken);

        // Aggregate order quantities by date and dish.
        // Cancelled orders are excluded.

        var sold = await db.Orders
            .AsNoTracking()
            .Where(order =>
                order.MenuDate >= from &&
                order.MenuDate <= to &&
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
                menuItemId == null ||
                sale.MenuItemId == menuItemId)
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

        // Build a lookup of portions sold.

        var soldByDateAndItem = sold.ToDictionary(
            row => (row.Date, row.MenuItemId),
            row => row.PortionsSold);

        // Combine offered dishes with actual sales.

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
                false))
            .OrderBy(row => row.Date)
            .ThenBy(
                row => row.MenuItemName,
                StringComparer.OrdinalIgnoreCase)
            .ThenBy(row => row.MenuItemId)
            .ToArray();

        return rows;
    }
}
