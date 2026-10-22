using CampusCanteen.Api.Domain.MenuItems;
using Xunit;

namespace CampusCanteen.Api.Tests;

public class MenuItemTests
{
    [Fact]
    public void GivenValidData_WhenCreatingMenuItem_ThenPreservesAllValues()
    {
        var item = new MenuItem("Pizza", "Pizza Margherita", 25.50m,
            ["Faina", "Mozzarella"], ["Gluten", "Lapte"]);

        Assert.NotEqual(Guid.Empty, item.Id);
        Assert.Equal("Pizza", item.Title);
        Assert.Equal("Pizza Margherita", item.Description);
        Assert.Equal(25.50m, item.Price);
        Assert.Equal(new[] { "Faina", "Mozzarella" }, item.Ingredients);
        Assert.Equal(new[] { "Gluten", "Lapte" }, item.Allergens);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void GivenMissingTitle_WhenCreatingMenuItem_ThenThrowsArgumentException(string? title)
    {
        Assert.Throws<ArgumentException>(() => CreateItem(title: title!));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void GivenNonPositivePrice_WhenCreatingMenuItem_ThenThrowsArgumentException(int price)
    {
        Assert.Throws<ArgumentException>(() => CreateItem(price: price));
    }

    [Fact]
    public void GivenSmallPositivePrice_WhenCreatingMenuItem_ThenAcceptsPrice()
    {
        Assert.Equal(0.01m, CreateItem(price: 0.01m).Price);
    }

    [Fact]
    public void GivenNullIngredients_WhenCreatingMenuItem_ThenThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new MenuItem(
            "Supa", "Supa de legume", 10m, null!, []));
    }

    [Fact]
    public void GivenEmptyIngredients_WhenCreatingMenuItem_ThenThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new MenuItem(
            "Supa", "Supa de legume", 10m, [], []));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void GivenInvalidIngredient_WhenCreatingMenuItem_ThenThrowsArgumentException(string? ingredient)
    {
        Assert.Throws<ArgumentException>(() => new MenuItem(
            "Supa", "Supa de legume", 10m, ["Morcov", ingredient!], []));
    }

    [Fact]
    public void GivenNullAllergens_WhenCreatingMenuItem_ThenThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new MenuItem(
            "Supa", "Supa de legume", 10m, ["Morcov"], null!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void GivenInvalidAllergen_WhenCreatingMenuItem_ThenThrowsArgumentException(string? allergen)
    {
        Assert.Throws<ArgumentException>(() => new MenuItem(
            "Supa", "Supa de legume", 10m, ["Morcov"], ["Lapte", allergen!]));
    }

    [Fact]
    public void GivenEmptyAllergens_WhenCreatingMenuItem_ThenAcceptsItem()
    {
        Assert.Empty(CreateItem().Allergens);
    }

    [Fact]
    public void GivenInputArrays_WhenCreatingMenuItem_ThenCopiesArraysToPreventExternalChanges()
    {
        string[] ingredients = ["Faina"];
        string[] allergens = ["Gluten"];
        var item = new MenuItem("Paine", "Paine integrala", 5m, ingredients, allergens);

        ingredients[0] = "Modificat";
        allergens[0] = "Modificat";

        Assert.Equal("Faina", Assert.Single(item.Ingredients));
        Assert.Equal("Gluten", Assert.Single(item.Allergens));
    }

    [Fact]
    public void GivenMenuItemCollections_WhenModifyingThroughListInterface_ThenThrowsNotSupportedException()
    {
        var item = new MenuItem("Paine", "Paine integrala", 5m, ["Faina"], ["Gluten"]);

        Assert.Throws<NotSupportedException>(() => ((IList<string>)item.Ingredients)[0] = "Modificat");
        Assert.Throws<NotSupportedException>(() => ((IList<string>)item.Allergens)[0] = "Modificat");
    }

    private static MenuItem CreateItem(string title = "Supa", decimal price = 10m) =>
        new(title, "Supa de legume", price, ["Morcov"], []);
}
