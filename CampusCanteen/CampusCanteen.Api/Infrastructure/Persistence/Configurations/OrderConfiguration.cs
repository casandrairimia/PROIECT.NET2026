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
        builder.Property(order => order.StudentId).IsRequired();
        builder.Property(order => order.DailyMenuId).IsRequired();
        builder.Property(order => order.MenuDate).IsRequired();
        builder.Property(order => order.PlacedAt).IsRequired();
        builder.Property(order => order.CancellationDeadline).IsRequired();
        builder.Property(order => order.Status).IsRequired();
        builder.Property(order => order.TotalPrice).IsRequired();
        builder.Property(order => order.Version)
            .IsRequired()
            .IsConcurrencyToken();

        builder.HasOne(order => order.PickupWindow)
            .WithMany()
            .HasForeignKey("PickupWindowId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(order => order.Lines)
            .WithOne()
            .HasForeignKey("OrderId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(order => order.Lines)
            .HasField("_lines")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
