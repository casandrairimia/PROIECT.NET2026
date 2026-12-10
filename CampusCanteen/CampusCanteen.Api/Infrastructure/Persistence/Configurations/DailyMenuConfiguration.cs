using CampusCanteen.Api.Domain.DailyMenus;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Api.Infrastructure.Persistence.Configurations;

public sealed class DailyMenuConfiguration : IEntityTypeConfiguration<DailyMenu>
{
    public const string EntriesForeignKey = "DailyMenuId";

    public void Configure(EntityTypeBuilder<DailyMenu> builder)
    {
        builder.ToTable("DailyMenus");

        builder.HasKey(menu => menu.Id);
        builder.Property(menu => menu.Id).ValueGeneratedNever();

        builder.Property(menu => menu.Date).IsRequired();
        builder.HasIndex(menu => menu.Date).IsUnique();
        builder.Property(menu => menu.OrderCutoff).IsRequired();
        builder.Property(menu => menu.IsPublished).IsRequired();

        builder.HasMany(menu => menu.Entries)
            .WithOne()
            .HasForeignKey(EntriesForeignKey)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(menu => menu.Entries)
            .HasField("_entries")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
