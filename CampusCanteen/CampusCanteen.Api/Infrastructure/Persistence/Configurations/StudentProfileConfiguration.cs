using CampusCanteen.Api.Domain.StudentProfiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Api.Infrastructure.Persistence.Configurations;

public sealed class StudentProfileConfiguration : IEntityTypeConfiguration<StudentProfile>
{
    public void Configure(EntityTypeBuilder<StudentProfile> builder)
    {
        builder.ToTable("StudentProfiles");
        builder.HasKey(profile => profile.StudentId);
        builder.Property(profile => profile.StudentId).ValueGeneratedNever();
        builder.Property(profile => profile.FullName).HasMaxLength(StudentProfile.FullNameMaxLength);
        builder.Property(profile => profile.Phone).HasMaxLength(StudentProfile.PhoneMaxLength);
        builder.PrimitiveCollection(profile => profile.Allergens).IsRequired().HasDefaultValueSql("'[]'");
        builder.Property(profile => profile.Version).IsConcurrencyToken();
    }
}
