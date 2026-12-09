using CampusCanteen.Api.Domain.Waitlist;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Api.Infrastructure.Persistence;

public sealed class StockWaitlistConfiguration : IEntityTypeConfiguration<StockWaitlistEntry>
{
    public void Configure(EntityTypeBuilder<StockWaitlistEntry> builder)
    {
        builder.ToTable("StockWaitlist");
        builder.HasKey(e => e.Id);
        
        builder.Property(e => e.StudentId).IsRequired();
        builder.Property(e => e.DailyMenuEntryId).IsRequired();
        builder.Property(e => e.MenuDate).IsRequired();
        builder.Property(e => e.EnrolledAt).IsRequired();

        // Unique constraint: one student can only enroll once per entry
        builder.HasIndex(e => new { e.StudentId, e.DailyMenuEntryId }).IsUnique();
        
        // Index for querying all students waiting for a specific entry
        builder.HasIndex(e => e.DailyMenuEntryId);
    }
}
