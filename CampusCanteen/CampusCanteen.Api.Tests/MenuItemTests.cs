using CampusCanteen.Api.Domain.MenuItems;
using Xunit;

namespace CampusCanteen.Api.Tests;

public class MenuItemTests
{
    [Fact]
    public void Create_WithValidData_PreservesAllValues()
    {
        var id = Guid.NewGuid();

        var item = MenuItem.Create(id, "Pizza", "Pizza Margherita", 25.50m,
            ["Faina", "Mozzarella"], ["Gluten", "Lapte"]).Value!;

        Assert.Equal(id, item.Id);
        Assert.Equal("Pizza", item.Title);
        Assert.Equal("Pizza Margherita", item.Description);
        Assert.Equal(25.50m, item.Price);
        Assert.Equal(new[] { "Faina", "Mozzarella" }, item.Ingredients);
        Assert.Equal(new[] { "Gluten", "Lapte" }, item.Allergens);
    }

    [Fact]
    public void Create_WithEmptyId_ReturnsFailure()
    {
        Assert.True((MenuItem.Create(Guid.Empty, "Pizza", "Pizza Margherita", 25.50m,
                ["Faina", "Mozzarella"], ["Gluten", "Lapte"])).IsFailure);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void Create_WithMissingTitle_ReturnsFailure(string? title)
    {
        Assert.True((MenuItem.Create(Guid.NewGuid(), title!, "Desc", 10m, ["Ingredient"], [])).IsFailure);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_WithNonPositivePrice_ReturnsFailure(int price)
    {
        Assert.True((MenuItem.Create(Guid.NewGuid(), "Supa", "Desc", price, ["Ingredient"], [])).IsFailure);
    }

    [Fact]
    public void Create_WithSmallPositivePrice_AcceptsPrice()
    {
        Assert.Equal(0.01m, CreateItem(price: 0.01m).Price);
    }

    [Fact]
    public void Create_WithNullIngredients_ReturnsFailure()
    {
        Assert.True((MenuItem.Create(
            Guid.NewGuid(), "Supa", "Supa de legume", 10m, null!, [])).IsFailure);
    }

    [Fact]
    public void Create_WithEmptyIngredients_ReturnsFailure()
    {
        Assert.True((MenuItem.Create(
            Guid.NewGuid(), "Supa", "Supa de legume", 10m, [], [])).IsFailure);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithInvalidIngredient_ReturnsFailure(string? ingredient)
    {
        Assert.True((MenuItem.Create(
            Guid.NewGuid(), "Supa", "Supa de legume", 10m, ["Morcov", ingredient!], [])).IsFailure);
    }

    [Fact]
    public void Create_WithNullAllergens_ReturnsFailure()
    {
        Assert.True((MenuItem.Create(
            Guid.NewGuid(), "Supa", "Supa de legume", 10m, ["Morcov"], null!)).IsFailure);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithInvalidAllergen_ReturnsFailure(string? allergen)
    {
        Assert.True((MenuItem.Create(
            Guid.NewGuid(), "Supa", "Supa de legume", 10m, ["Morcov"], ["Lapte", allergen!])).IsFailure);
    }

    [Fact]
    public void Create_WithEmptyAllergens_AcceptsItem()
    {
        Assert.Empty(CreateItem().Allergens);
    }

    [Fact]
    public void Create_CopiesInputArrays_ToPreventExternalChanges()
    {
        string[] ingredients = ["Faina"];
        string[] allergens = ["Gluten"];
        var item = MenuItem.Create(Guid.NewGuid(), "Paine", "Paine integrala", 5m, ingredients, allergens).Value!;

        ingredients[0] = "Modificat";
        allergens[0] = "Modificat";

        Assert.Equal("Faina", Assert.Single(item.Ingredients));
        Assert.Equal("Gluten", Assert.Single(item.Allergens));
    }

    [Fact]
    public void Collections_RejectModificationThroughListInterface()
    {
        var item = MenuItem.Create(Guid.NewGuid(), "Paine", "Paine integrala", 5m, ["Faina"], ["Gluten"]).Value!;

        Assert.Throws<NotSupportedException>(() => ((IList<string>)item.Ingredients)[0] = "Modificat");
        Assert.Throws<NotSupportedException>(() => ((IList<string>)item.Allergens)[0] = "Modificat");
    }

    private static MenuItem CreateItem(string title = "Supa", decimal price = 10m) =>
        MenuItem.Create(Guid.NewGuid(), title, "Supa de legume", price, ["Morcov"], []).Value!;
}
