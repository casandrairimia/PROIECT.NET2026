using CampusCanteen.Api.Domain.Favorites;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Api.Infrastructure.Persistence.Configurations;

public sealed class FavoriteMenuAlertConfiguration : IEntityTypeConfiguration<FavoriteMenuAlert>
{
    public void Configure(EntityTypeBuilder<FavoriteMenuAlert> builder)
    {
        builder.ToTable("FavoriteMenuAlerts");
        builder.HasKey(alert => new { alert.MenuDate, alert.StudentId, alert.MenuItemId });
    }
}
