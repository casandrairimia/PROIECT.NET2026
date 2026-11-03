using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CampusCanteen.Api.Infrastructure.Persistence;

public sealed class CampusCanteenDesignTimeDbContextFactory
    : IDesignTimeDbContextFactory<CampusCanteenDbContext>
{
    public CampusCanteenDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<CampusCanteenDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;

        return new CampusCanteenDbContext(options);
    }
}
