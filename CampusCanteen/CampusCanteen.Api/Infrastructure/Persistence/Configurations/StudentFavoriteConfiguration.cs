using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Domain.Favorites;
using CampusCanteen.Api.Domain.MenuItems;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusCanteen.Api.Infrastructure.Persistence.Configurations;

public sealed class StudentFavoriteConfiguration : IEntityTypeConfiguration<StudentFavorite>
{
    public void Configure(EntityTypeBuilder<StudentFavorite> builder)
    {
        builder.ToTable("StudentFavorites");
        builder.HasKey(favorite => new { favorite.StudentId, favorite.MenuItemId });
        builder.HasOne<StudentAccount>().WithMany().HasForeignKey(favorite => favorite.StudentId);
        builder.HasOne<MenuItem>().WithMany().HasForeignKey(favorite => favorite.MenuItemId);
    }
}
