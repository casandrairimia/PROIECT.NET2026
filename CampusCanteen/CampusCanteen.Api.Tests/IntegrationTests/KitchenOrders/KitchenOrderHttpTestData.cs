using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Features.KitchenOrders.MarkOrderPickedUp;
using CampusCanteen.Api.Features.KitchenOrders.MarkOrderNoShow;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Infrastructure.Persistence.Configurations;
using CampusCanteen.Api.Tests.Fakes;
using CampusCanteen.Api.Tests.Features.KitchenOrders;
using CampusCanteen.Api.Tests.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CampusCanteen.Api.Tests.IntegrationTests.KitchenOrders;

internal static class KitchenOrderHttpTestData
{
    // Only the unfinished orders storage is replaced. Menus, dishes and windows use real SQLite.
    public static WebApplicationFactory<Program> WithOrders(
        SqliteWebApplicationFactory parent, FakeOrderReadRepository reader) =>
        parent.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IOrderReadRepository>(reader);
            services.AddCqrsHandlers();
        }));

    public static WebApplicationFactory<Program> WithoutOrderUpdates(SqliteWebApplicationFactory parent) =>
        parent.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IOrderRepository>();
            services.RemoveAll<ICommandHandler<MarkOrderPickedUpCommand, Result<bool>>>();
            services.RemoveAll<ICommandHandler<MarkOrderNoShowCommand, Result<bool>>>();
        }));

    public static WebApplicationFactory<Program> WithOrderUpdates(
        SqliteWebApplicationFactory parent, FakeOrderRepository repository, ManualTimeProvider clock) =>
        parent.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IOrderRepository>(repository);
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(clock);
            services.AddCqrsHandlers();
        }));

    public static async Task<(MenuItem Item, DailyMenu Menu, PickupWindow Window)> SeedAsync(
        WebApplicationFactory<Program> factory)
    {
        var item = KitchenOrderTestData.CreateItem();
        var menu = KitchenOrderTestData.CreateMenu(item);
        var window = KitchenOrderTestData.CreateWindow();
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusCanteenDbContext>();
        db.MenuItems.Add(item);
        db.DailyMenus.Add(menu);
        db.PickupWindows.Add(window);
        db.Entry(window).Property(PickupWindowConfiguration.StartsAtUtcTicks).CurrentValue = window.StartsAt.UtcTicks;
        await db.SaveChangesAsync();
        return (item, menu, window);
    }

    public static async Task<int> ReadStockAsync(WebApplicationFactory<Program> factory, Guid menuId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var menu = await scope.ServiceProvider.GetRequiredService<CampusCanteenDbContext>()
            .DailyMenus.AsNoTracking().Include(menu => menu.Entries).SingleAsync(menu => menu.Id == menuId);
        return menu.Entries.Single().AvailableStock;
    }

    public static string Query(DateTimeOffset startsAt) =>
        $"?startsAt={Uri.EscapeDataString(startsAt.ToString("O"))}";
}
