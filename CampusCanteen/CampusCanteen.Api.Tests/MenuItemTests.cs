using DefaultNamespace;
using Xunit;

namespace CampusCanteen.Api.Tests;

public class MenuItemTests
{
    [Fact]
    public void Constructor_WithValidData_PreservesAllValues()
    {
        var id = Guid.NewGuid();

        var item = new MenuItem(id, "Pizza", "Pizza Margherita", 25.50m,
            ["Faina", "Mozzarella"], ["Gluten", "Lapte"]);

        Assert.Equal(id, item.Id);
        Assert.Equal("Pizza", item.Title);
        Assert.Equal("Pizza Margherita", item.Description);
        Assert.Equal(25.50m, item.Price);
        Assert.Equal(new[] { "Faina", "Mozzarella" }, item.Ingredients);
        Assert.Equal(new[] { "Gluten", "Lapte" }, item.Allergens);
    }

    [Fact]
    public void Constructor_WithEmptyId_GeneratesDistinctNonEmptyIds()
    {
        var first = CreateItem();
        var second = CreateItem();

        Assert.NotEqual(Guid.Empty, first.Id);
        Assert.NotEqual(Guid.Empty, second.Id);
        Assert.NotEqual(first.Id, second.Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void Constructor_WithMissingTitle_ThrowsArgumentNullException(string? title)
    {
        Assert.Throws<ArgumentNullException>(() => CreateItem(title: title!));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_WithNonPositivePrice_ThrowsArgumentException(int price)
    {
        var exception = Assert.Throws<ArgumentException>(() => CreateItem(price: price));

        Assert.Equal("Pretul trebuie sa fie pozitiv!", exception.Message);
    }

    [Fact]
    public void Constructor_WithSmallPositivePrice_AcceptsPrice()
    {
        Assert.Equal(0.01m, CreateItem(price: 0.01m).Price);
    }

    [Fact]
    public void Constructor_WithNullIngredients_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new MenuItem(
            Guid.Empty, "Supa", "Supa de legume", 10m, null!, []));
    }

    [Fact]
    public void Constructor_WithEmptyIngredients_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new MenuItem(
            Guid.Empty, "Supa", "Supa de legume", 10m, [], []));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithInvalidIngredient_ThrowsArgumentException(string? ingredient)
    {
        var exception = Assert.Throws<ArgumentException>(() => new MenuItem(
            Guid.Empty, "Supa", "Supa de legume", 10m, ["Morcov", ingredient!], []));

        Assert.Equal("Ingredient invalid!", exception.Message);
    }

    [Fact]
    public void Constructor_WithNullAllergens_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new MenuItem(
            Guid.Empty, "Supa", "Supa de legume", 10m, ["Morcov"], null!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithInvalidAllergen_ThrowsArgumentException(string? allergen)
    {
        var exception = Assert.Throws<ArgumentException>(() => new MenuItem(
            Guid.Empty, "Supa", "Supa de legume", 10m, ["Morcov"], ["Lapte", allergen!]));

        Assert.Equal("Alergen invalid!", exception.Message);
    }

    [Fact]
    public void Constructor_WithEmptyAllergens_AcceptsItem()
    {
        Assert.Empty(CreateItem().Allergens);
    }

    [Fact]
    public void Constructor_CopiesInputArrays_ToPreventExternalChanges()
    {
        string[] ingredients = ["Faina"];
        string[] allergens = ["Gluten"];
        var item = new MenuItem(Guid.Empty, "Paine", "Paine integrala", 5m, ingredients, allergens);

        ingredients[0] = "Modificat";
        allergens[0] = "Modificat";

        Assert.Equal("Faina", Assert.Single(item.Ingredients));
        Assert.Equal("Gluten", Assert.Single(item.Allergens));
    }

    [Fact]
    public void Collections_RejectModificationThroughListInterface()
    {
        var item = new MenuItem(Guid.Empty, "Paine", "Paine integrala", 5m, ["Faina"], ["Gluten"]);

        Assert.Throws<NotSupportedException>(() => ((IList<string>)item.Ingredients)[0] = "Modificat");
        Assert.Throws<NotSupportedException>(() => ((IList<string>)item.Allergens)[0] = "Modificat");
    }

    private static MenuItem CreateItem(string title = "Supa", decimal price = 10m) =>
        new(Guid.Empty, title, "Supa de legume", price, ["Morcov"], []);
}
