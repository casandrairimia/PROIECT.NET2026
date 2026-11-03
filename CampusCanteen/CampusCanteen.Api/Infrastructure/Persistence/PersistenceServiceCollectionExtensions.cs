using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Infrastructure.Persistence;

public static class PersistenceServiceCollectionExtensions
{
    public const string ConnectionStringName = "CampusCanteen";

    public static IServiceCollection AddSqlitePersistence(
        this IServiceCollection services,
        Action<DbContextOptionsBuilder> configureOptions)
    {
        ArgumentNullException.ThrowIfNull(configureOptions);

        services.AddDbContext<CampusCanteenDbContext>(configureOptions);
        services.AddScoped<IMenuItemRepository, EfMenuItemRepository>();
        services.AddScoped<IDailyMenuRepository, EfDailyMenuRepository>();
        services.AddScoped<IPickupWindowRepository, EfPickupWindowRepository>();
        services.AddScoped<IOrderRepository, EfOrderRepository>();
        services.AddScoped<IOrderReadRepository, EfKitchenOrderReadRepository>();
        return services;
    }

    // Creates the schema of a fresh database; an existing database is left untouched.
    public static async Task InitializeDatabaseAsync(
        this IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusCanteenDbContext>();
        await db.Database.EnsureCreatedAsync(cancellationToken);
    }
}
