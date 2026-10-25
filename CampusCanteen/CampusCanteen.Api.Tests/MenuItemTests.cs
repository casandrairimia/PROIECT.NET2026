using CampusCanteen.Api.Domain.MenuItems;
using Xunit;

namespace CampusCanteen.Api.Tests;

public class MenuItemTests
{
    [Fact]
    public void GivenValidData_WhenCreatingMenuItem_ThenPreservesAllValues()
    {
        var item = MenuItem.Create("Pizza", "Pizza Margherita", 25.50m,
            ["Faina", "Mozzarella"], ["Gluten", "Lapte"]).Value;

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
        Assert.True(MenuItem.Create(title!, "Supa de legume", 10m, ["Morcov"], []).IsFailure);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void GivenNonPositivePrice_WhenCreatingMenuItem_ThenThrowsArgumentException(int price)
    {
        Assert.True(MenuItem.Create("Supa", "Supa de legume", price, ["Morcov"], []).IsFailure);
    }

    [Fact]
    public void GivenSmallPositivePrice_WhenCreatingMenuItem_ThenAcceptsPrice()
    {
        Assert.Equal(0.01m, CreateItem(price: 0.01m).Price);
    }

    [Fact]
    public void GivenNullIngredients_WhenCreatingMenuItem_ThenThrowsArgumentNullException()
    {
        Assert.True((MenuItem.Create(
            "Supa", "Supa de legume", 10m, null!, [])).IsFailure);
    }

    [Fact]
    public void GivenEmptyIngredients_WhenCreatingMenuItem_ThenThrowsArgumentException()
    {
        Assert.True((MenuItem.Create(
            "Supa", "Supa de legume", 10m, [], [])).IsFailure);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void GivenInvalidIngredient_WhenCreatingMenuItem_ThenThrowsArgumentException(string? ingredient)
    {
        Assert.True((MenuItem.Create(
            "Supa", "Supa de legume", 10m, ["Morcov", ingredient!], [])).IsFailure);
    }

    [Fact]
    public void GivenNullAllergens_WhenCreatingMenuItem_ThenThrowsArgumentNullException()
    {
        Assert.True((MenuItem.Create(
            "Supa", "Supa de legume", 10m, ["Morcov"], null!)).IsFailure);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void GivenInvalidAllergen_WhenCreatingMenuItem_ThenThrowsArgumentException(string? allergen)
    {
        Assert.True((MenuItem.Create(
            "Supa", "Supa de legume", 10m, ["Morcov"], ["Lapte", allergen!])).IsFailure);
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
        var item = MenuItem.Create("Paine", "Paine integrala", 5m, ingredients, allergens).Value;

        ingredients[0] = "Modificat";
        allergens[0] = "Modificat";

        Assert.Equal("Faina", Assert.Single(item.Ingredients));
        Assert.Equal("Gluten", Assert.Single(item.Allergens));
    }

    [Fact]
    public void GivenMenuItemCollections_WhenModifyingThroughListInterface_ThenThrowsNotSupportedException()
    {
        var item = MenuItem.Create("Paine", "Paine integrala", 5m, ["Faina"], ["Gluten"]).Value;

        Assert.Throws<NotSupportedException>(() => ((IList<string>)item.Ingredients)[0] = "Modificat");
        Assert.Throws<NotSupportedException>(() => ((IList<string>)item.Allergens)[0] = "Modificat");
    }

    private static MenuItem CreateItem(string title = "Supa", decimal price = 10m) =>
        MenuItem.Create(title, "Supa de legume", price, ["Morcov"], []).Value;
}
