using CampusCanteen.Api.Domain.Notifications;
using CampusCanteen.Api.Domain.Orders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Api.Infrastructure.Persistence.Configurations;

public sealed class OrderNotificationConfiguration : IEntityTypeConfiguration<OrderNotification>
{
    public void Configure(EntityTypeBuilder<OrderNotification> builder)
    {
        builder.ToTable("OrderNotifications");
        builder.HasKey(notification => notification.Id);
        builder.Property(notification => notification.Id).ValueGeneratedNever();
        builder.Property(notification => notification.Message).HasMaxLength(200);
        builder.Property(notification => notification.CreatedAt).HasConversion(
            value => value.UtcTicks, value => new DateTimeOffset(value, TimeSpan.Zero));
        builder.HasIndex(notification => new { notification.StudentId, notification.CreatedAt });
        builder.HasIndex(notification => new { notification.OrderId, notification.OrderVersion });
        builder.HasOne<Order>().WithMany().HasForeignKey(notification => notification.OrderId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
