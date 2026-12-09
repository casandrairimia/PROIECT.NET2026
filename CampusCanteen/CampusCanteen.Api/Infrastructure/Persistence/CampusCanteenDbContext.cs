using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Domain.StudentProfiles;
using CampusCanteen.Api.Domain.Notifications;
using CampusCanteen.Api.Domain.Waitlist;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Infrastructure.Persistence;

public sealed class CampusCanteenDbContext(DbContextOptions<CampusCanteenDbContext> options, TimeProvider? timeProvider = null)
    : DbContext(options)
{
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<DailyMenu> DailyMenus => Set<DailyMenu>();
    public DbSet<PickupWindow> PickupWindows => Set<PickupWindow>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<StudentAccount> StudentAccounts => Set<StudentAccount>();
    public DbSet<OtpChallenge> OtpChallenges => Set<OtpChallenge>();

    public DbSet<StudentProfile> StudentProfiles => Set<StudentProfile>();
    public DbSet<SyntheticDemandObservation> SyntheticDemandObservations => Set<SyntheticDemandObservation>();

    public DbSet<OrderNotification> OrderNotifications => Set<OrderNotification>();
    public DbSet<StockWaitlistEntry> StockWaitlist => Set<StockWaitlistEntry>();

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        SaveChangesAsync(true, cancellationToken);

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        // Order, reservations and notifications are committed by the same EF transaction.
        await OrderNotificationWriter.StageAsync(this, (timeProvider ?? TimeProvider.System).GetUtcNow(), cancellationToken);
        return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CampusCanteenDbContext).Assembly);
}
