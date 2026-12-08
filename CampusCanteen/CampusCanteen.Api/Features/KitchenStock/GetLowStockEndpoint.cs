using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Features.KitchenStock;

public sealed class KitchenStockOptions
{
    public int LowStockThreshold { get; set; }
}

public sealed record LowStockItem(Guid EntryId, string Name, int AvailableStock);
public sealed record LowStockResponse(int Threshold, IReadOnlyList<LowStockItem> Items);

public static class GetLowStockEndpoint
{
    public static void MapKitchenStockEndpoints(this WebApplication app)
    {
        app.MapGet("/api/v1/kitchen/stock/low", Handle)
            .RequireAuthorization(AuthPolicies.KitchenStaff)
            .WithName("V1GetKitchenLowStock")
            .WithSummary("Lists dishes below the available stock threshold for the selected date")
            .Produces<LowStockResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);
    }

    private static async Task<LowStockResponse> Handle(
        DateOnly date, CampusCanteenDbContext db, IOptionsSnapshot<KitchenStockOptions> options,
        CancellationToken cancellationToken)
    {
        var threshold = options.Value.LowStockThreshold;
        var items = await (
            from menu in db.DailyMenus
            where menu.Date == date
            from entry in menu.Entries
            join dish in db.MenuItems on entry.MenuItemId equals dish.Id
            where entry.AvailableStock < threshold
            orderby entry.AvailableStock, dish.Title, entry.Id
            select new LowStockItem(entry.Id, dish.Title, entry.AvailableStock)
        ).ToListAsync(cancellationToken);

        return new LowStockResponse(threshold, items);
    }
}
