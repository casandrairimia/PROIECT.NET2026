using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Domain.Reviews;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Api.Infrastructure.Persistence.Configurations;

public sealed class MenuItemReviewConfiguration : IEntityTypeConfiguration<MenuItemReview>
{
    public void Configure(EntityTypeBuilder<MenuItemReview> builder)
    {
        builder.ToTable("MenuItemReviews");
        builder.HasKey(review => review.Id);
        builder.Property(review => review.Id).ValueGeneratedNever();
        builder.Property(review => review.Comment).HasMaxLength(MenuItemReview.MaxCommentLength);
        // SQLite cannot sort DateTimeOffset; UTC ticks keep the newest-first order in the database.
        builder.Property(review => review.CreatedAt).HasConversion(
            value => value.UtcTicks, value => new DateTimeOffset(value, TimeSpan.Zero));
        // One review per student and dish, including when two requests arrive at the same time.
        builder.HasIndex(review => new { review.StudentId, review.MenuItemId }).IsUnique();
        builder.HasIndex(review => new { review.MenuItemId, review.CreatedAt });
        builder.HasOne<MenuItem>().WithMany().HasForeignKey(review => review.MenuItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
