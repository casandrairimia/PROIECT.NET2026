using CampusCanteen.Api.Domain.DailyMenus;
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
        builder.HasOne<DailyMenuEntry>().WithMany()
            .HasForeignKey(line => line.DailyMenuEntryId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex("OrderId", nameof(OrderLine.DailyMenuEntryId)).IsUnique();
    }
}
