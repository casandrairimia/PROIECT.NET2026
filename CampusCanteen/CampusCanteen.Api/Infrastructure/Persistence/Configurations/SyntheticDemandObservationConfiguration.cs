using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Api.Infrastructure.Persistence.Configurations;

public sealed class SyntheticDemandObservationConfiguration
    : IEntityTypeConfiguration<SyntheticDemandObservation>
{
    public void Configure(
        EntityTypeBuilder<SyntheticDemandObservation> builder)
    {
        builder.ToTable("SyntheticDemandObservations");

        builder.HasKey(x => new
        {
            x.Scenario,
            x.Date,
            x.MenuItemId
        });

        builder.Property(x => x.Scenario)
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(x => x.MenuItemName)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.PortionsSold)
            .IsRequired();

        builder.Property(x => x.Seed)
            .IsRequired();

        builder.Property(x => x.GeneratedAtUtc)
            .IsRequired();

        builder.Ignore(x => x.IsSynthetic);
    }
}