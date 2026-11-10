using CampusCanteen.Api.Domain.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Api.Infrastructure.Persistence.Configurations;

public sealed class StudentAccountConfiguration
    : IEntityTypeConfiguration<StudentAccount>
{
    public void Configure(EntityTypeBuilder<StudentAccount> builder)
    {
        builder.ToTable("StudentAccounts");
        builder.HasKey(account => account.Id);
        builder.HasIndex(account => account.NormalizedEmail).IsUnique();
        builder.Property(account => account.EmailVerificationAttempts).IsConcurrencyToken();
        builder.Property(account => account.EmailVerificationHash).IsConcurrencyToken();
    }
}
