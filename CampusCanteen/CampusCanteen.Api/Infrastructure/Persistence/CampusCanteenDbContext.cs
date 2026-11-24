using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Domain.StudentProfiles;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Infrastructure.Persistence;

public sealed class CampusCanteenDbContext(DbContextOptions<CampusCanteenDbContext> options)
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

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CampusCanteenDbContext).Assembly);
}
