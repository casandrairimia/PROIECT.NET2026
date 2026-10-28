using CampusCanteen.Api.Domain.DailyMenus;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Api.Infrastructure.Persistence.Configurations;

public sealed class DailyMenuEntryConfiguration : IEntityTypeConfiguration<DailyMenuEntry>
{
    public void Configure(EntityTypeBuilder<DailyMenuEntry> builder)
    {
        builder.ToTable("DailyMenuEntries");

        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.Id).ValueGeneratedNever();

        // No FK to MenuItems: deletion of referenced items is decided by MenuItemDeletionPolicy.
        builder.Property(entry => entry.MenuItemId).IsRequired();
        builder.Property(entry => entry.InitialStock).IsRequired();
        builder.Property(entry => entry.AvailableStock).IsRequired();

        // Application-managed version: the domain increments it, EF checks the original value on save.
        builder.Property(entry => entry.Version)
            .IsRequired()
            .ValueGeneratedNever()
            .IsConcurrencyToken();

        builder.Ignore(entry => entry.ReservedCount);
    }
}
