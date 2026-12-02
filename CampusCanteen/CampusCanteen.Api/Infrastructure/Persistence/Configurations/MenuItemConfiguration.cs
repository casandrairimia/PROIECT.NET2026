using System.Text.Json;
using CampusCanteen.Api.Domain.MenuItems;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace CampusCanteen.Api.Infrastructure.Persistence.Configurations;

public sealed class MenuItemConfiguration : IEntityTypeConfiguration<MenuItem>
{
    // Lists are stored as JSON arrays so order, duplicates and empty lists survive a round trip.
    private static readonly ValueConverter<IReadOnlyList<string>, string> StringListConverter = new(
        list => JsonSerializer.Serialize(list, (JsonSerializerOptions?)null),
        json => Array.AsReadOnly(JsonSerializer.Deserialize<string[]>(json, (JsonSerializerOptions?)null) ?? Array.Empty<string>()));

    private static readonly ValueComparer<IReadOnlyList<string>> StringListComparer = new(
        (left, right) => left == null ? right == null : right != null && left.SequenceEqual(right),
        list => list.Aggregate(0, (hash, value) => HashCode.Combine(hash, value.GetHashCode())),
        list => Array.AsReadOnly(list.ToArray()));

    public void Configure(EntityTypeBuilder<MenuItem> builder)
    {
        builder.ToTable("MenuItems");

        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();

        builder.Property(item => item.Title)
            .IsRequired()
            .HasMaxLength(MenuItem.MaxNameLength);

        builder.Property(item => item.Description)
            .IsRequired()
            .HasMaxLength(MenuItem.MaxDescriptionLength);

        // The SQLite provider stores decimal as TEXT, which keeps the exact value.
        builder.Property(item => item.Price).IsRequired();

        builder.Property(item => item.ImageUrl).HasMaxLength(MenuItem.MaxImageUrlLength);

        builder.Property(item => item.Ingredients)
            .IsRequired()
            .HasConversion(StringListConverter, StringListComparer);

        builder.Property(item => item.Allergens)
            .IsRequired()
            .HasConversion(StringListConverter, StringListComparer);

        builder.Ignore(item => item.Name);
    }
}
