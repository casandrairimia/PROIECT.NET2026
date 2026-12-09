using CampusCanteen.Api.Domain.Orders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Api.Infrastructure.Persistence.Configurations;

public sealed class OrderIdempotencyKeyConfiguration :
    IEntityTypeConfiguration<OrderIdempotencyKey>
{
    public void Configure(EntityTypeBuilder<OrderIdempotencyKey> builder)
    {
        builder.ToTable("OrderIdempotencyKeys");
        builder.HasKey(k => new { k.StudentId, k.Key });   // unicitatea vine din baza de date, nu doar dintr-o verificare în cod
        builder.Property(k => k.Key).HasMaxLength(OrderIdempotencyKey.MaxLength);
        builder.Property(k => k.RequestHash).HasMaxLength(64).IsRequired();
        builder.Property(k => k.CreatedAt).HasConversion<string>();
        builder.HasOne<Order>().WithMany().HasForeignKey(k => k.OrderId).OnDelete(DeleteBehavior.Cascade);
    }
}
