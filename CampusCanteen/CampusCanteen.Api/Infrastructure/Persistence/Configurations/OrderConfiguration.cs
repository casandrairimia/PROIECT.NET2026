using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.Orders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Api.Infrastructure.Persistence.Configurations;

public sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders");
        builder.HasKey(order => order.Id);
        builder.Property(order => order.Id).ValueGeneratedNever();
        builder.Property(order => order.Version).IsConcurrencyToken();
        // PlacedAt comes from GetUtcNow; TEXT ordering keeps SQL pagination compatible with SQLite.
        builder.Property(order => order.PlacedAt).HasConversion<string>();
        builder.HasIndex(order => new { order.StudentId, order.Status });

        builder.HasOne<DailyMenu>().WithMany()
            .HasForeignKey(order => order.DailyMenuId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(order => order.PickupWindow).WithMany()
            .HasForeignKey("PickupWindowId").IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(order => order.Lines).WithOne()
            .HasForeignKey("OrderId").IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(order => order.Lines)
            .HasField("_lines").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
