using CampusCanteen.Api.Domain.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Api.Infrastructure.Persistence.Configurations;

public sealed class OtpChallengeConfiguration : IEntityTypeConfiguration<OtpChallenge>
{
    public void Configure(EntityTypeBuilder<OtpChallenge> builder)
    {
        builder.ToTable("OtpChallenges");
        builder.HasKey(challenge => challenge.Id);
        builder.Ignore(challenge => challenge.IsConsumed);
        builder.Property(challenge => challenge.CodeHash).IsRequired();
        // Two parallel attempts on the same code: only one may save.
        builder.Property(challenge => challenge.Attempts).IsConcurrencyToken();
        builder.Property(challenge => challenge.ConsumedAt).IsConcurrencyToken();
        builder.HasIndex(challenge => challenge.AccountId);
        builder.HasOne<StudentAccount>()
            .WithMany()
            .HasForeignKey(challenge => challenge.AccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
