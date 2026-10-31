using CampusCanteen.Api.Domain.Orders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Api.Infrastructure.Persistence.Configurations;

public sealed class OrderLineConfiguration : IEntityTypeConfiguration<OrderLine>
{
    public void Configure(EntityTypeBuilder<OrderLine> builder)
    {
        builder.ToTable("OrderLines");

        builder.HasKey(line => line.Id);
        builder.Property(line => line.Id).ValueGeneratedNever();
        builder.Property(line => line.DailyMenuEntryId).IsRequired();
        builder.Property(line => line.Quantity).IsRequired();
        builder.Property(line => line.UnitPrice).IsRequired();
        builder.Property(line => line.Subtotal).IsRequired();
    }
}
