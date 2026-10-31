using CampusCanteen.Api.Domain.Orders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Api.Infrastructure.Persistence.Configurations;

public sealed class PickupWindowConfiguration : IEntityTypeConfiguration<PickupWindow>
{
    // SQLite stores DateTimeOffset as text with its offset, so 12:00+02:00 and 10:00Z would differ.
    // This shadow column holds the UTC instant for the uniqueness check and lookups.
    public const string StartsAtUtcTicks = "StartsAtUtcTicks";

    public void Configure(EntityTypeBuilder<PickupWindow> builder)
    {
        builder.ToTable("PickupWindows");

        builder.HasKey(window => window.Id);
        builder.Property(window => window.Id).ValueGeneratedNever();

        builder.Property(window => window.StartsAt).IsRequired();
        builder.Property(window => window.EndsAt).IsRequired();
        builder.Property(window => window.Capacity).IsRequired();
        builder.Property(window => window.BookedCount).IsRequired();

        builder.Property<long>(StartsAtUtcTicks).IsRequired();
        builder.HasIndex(StartsAtUtcTicks).IsUnique();

        // Application-managed version: the domain increments it, EF checks the original value on save.
        builder.Property(window => window.Version)
            .IsRequired()
            .ValueGeneratedNever()
            .IsConcurrencyToken();

        builder.Ignore(window => window.AvailableSeats);
    }
}
