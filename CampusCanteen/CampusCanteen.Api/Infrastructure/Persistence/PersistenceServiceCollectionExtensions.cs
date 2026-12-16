using CampusCanteen.Api.Domain.Favorites;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Domain.Reviews;
using CampusCanteen.Api.Domain.StudentProfiles;
using CampusCanteen.Api.Domain.Notifications;
using CampusCanteen.Api.Domain.Waitlist;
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

        services.AddDbContext<CampusCanteenDbContext>(options =>
        {
            configureOptions(options);
            options.AddInterceptors(new SqliteTextNormalizationInterceptor());
        });
        services.AddScoped<IMenuItemRepository, EfMenuItemRepository>();
        services.AddScoped<IFavoriteRepository, EfFavoriteRepository>();
        services.AddScoped<IMenuCatalogRepository, EfMenuCatalogRepository>();
        services.AddScoped<IStudentAccountRepository, EfStudentAccountRepository>();
        services.AddScoped<IOtpChallengeRepository, EfOtpChallengeRepository>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<IDailyMenuRepository, EfDailyMenuRepository>();
        services.AddScoped<IPickupWindowRepository, EfPickupWindowRepository>();
        services.AddScoped<IOrderRepository, EfOrderRepository>();
        services.AddScoped<IOrderReadRepository, EfKitchenOrderReadRepository>();
        services.AddScoped<IStudentProfileRepository, EfStudentProfileRepository>();
        services.AddScoped<INotificationRepository, EfNotificationRepository>();
        services.AddScoped<IStockWaitlistRepository, StockWaitlistRepository>();
        services.AddScoped<IMenuItemReviewRepository, EfMenuItemReviewRepository>();
        return services;
    }

    // Schema changes are applied incrementally so existing data remains intact.
    public static async Task InitializeDatabaseAsync(
        this IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusCanteenDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }
}
