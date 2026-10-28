using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.MenuItems;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Domain.MenuItems;

public class MenuItemTests
{
    public static TheoryData<decimal> NonPositiveNormalizedPrices => new() { 0m, -1m, 0.004m };

    [Fact]
    public void Given_ValidData_When_CreatingMenuItem_Then_PreservesAllValues()
    {
        var result = MenuItem.Create("Pizza", "Pizza Margherita", 25.50m, ["Faina", "Mozzarella"], ["Gluten", "Lapte"]);

        result.IsSuccess.Should().BeTrue();
        result.Value.Id.Should().NotBe(Guid.Empty);
        result.Value.Title.Should().Be("Pizza");
        result.Value.Name.Should().Be("Pizza");
        result.Value.Description.Should().Be("Pizza Margherita");
        result.Value.Price.Should().Be(25.50m);
        result.Value.Ingredients.Should().Equal("Faina", "Mozzarella");
        result.Value.Allergens.Should().Equal("Gluten", "Lapte");
    }

    [Fact]
    public void Given_PaddedTitleAndDescription_When_CreatingMenuItem_Then_TrimsText()
    {
        var result = MenuItem.Create("  Soup  ", "  Cu smantana ", 12m, ["Vegetables"], []);

        result.IsSuccess.Should().BeTrue();
        result.Value.Title.Should().Be("Soup");
        result.Value.Description.Should().Be("Cu smantana");
    }

    [Fact]
    public void Given_NullDescription_When_CreatingMenuItem_Then_StoresEmptyDescription()
    {
        var result = MenuItem.Create("Soup", null, 12m, ["Vegetables"], []);

        result.IsSuccess.Should().BeTrue();
        result.Value.Description.Should().BeEmpty();
    }

    [Fact]
    public void Given_PriceWithMoreThanTwoDecimals_When_CreatingMenuItem_Then_RoundsPrice()
    {
        var result = MenuItem.Create("Soup", "Description", 9.999m, ["Vegetables"], []);

        result.IsSuccess.Should().BeTrue();
        result.Value.Price.Should().Be(10.00m);
    }

    [Fact]
    public void Given_SmallestPositivePrice_When_CreatingMenuItem_Then_AcceptsPrice()
    {
        var result = MenuItem.Create("Soup", "Description", 0.01m, ["Vegetables"], []);

        result.IsSuccess.Should().BeTrue();
        result.Value.Price.Should().Be(0.01m);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void Given_MissingTitle_When_CreatingMenuItem_Then_ReturnsValidationError(string? title)
    {
        var result = MenuItem.Create(title!, "Description", 10m, ["Vegetables"], []);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("MenuItem.EmptyTitle");
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public void Given_PaddedTitleAtMaximumLength_When_CreatingMenuItem_Then_AcceptsTrimmedTitle()
    {
        string title = $"  {new string('a', MenuItem.MaxNameLength)}  ";

        var result = MenuItem.Create(title, "Description", 10m, ["Vegetables"], []);

        result.IsSuccess.Should().BeTrue();
        result.Value.Title.Should().HaveLength(MenuItem.MaxNameLength);
    }

    [Fact]
    public void Given_TitleAboveMaximumLength_When_CreatingMenuItem_Then_ReturnsValidationError()
    {
        var result = MenuItem.Create(new string('a', MenuItem.MaxNameLength + 1), "Description", 10m, ["Vegetables"], []);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("MenuItem.MaxNameLength");
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public void Given_DescriptionAtMaximumLength_When_CreatingMenuItem_Then_AcceptsDescription()
    {
        var result = MenuItem.Create("Soup", new string('d', MenuItem.MaxDescriptionLength), 10m, ["Vegetables"], []);

        result.IsSuccess.Should().BeTrue();
        result.Value.Description.Should().HaveLength(MenuItem.MaxDescriptionLength);
    }

    [Fact]
    public void Given_DescriptionAboveMaximumLength_When_CreatingMenuItem_Then_ReturnsValidationError()
    {
        var result = MenuItem.Create("Soup", new string('d', MenuItem.MaxDescriptionLength + 1), 10m, ["Vegetables"], []);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("MenuItem.MaxDescriptionLength");
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Theory]
    [MemberData(nameof(NonPositiveNormalizedPrices))]
    public void Given_PriceNotPositiveAfterRounding_When_CreatingMenuItem_Then_ReturnsValidationError(decimal price)
    {
        var result = MenuItem.Create("Soup", "Description", price, ["Vegetables"], []);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("MenuItem.NormalizedPrice");
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public void Given_NullIngredients_When_CreatingMenuItem_Then_ReturnsValidationError()
    {
        var result = MenuItem.Create("Soup", "Description", 10m, null, []);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("MenuItem.NullIngredients");
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public void Given_NoIngredients_When_CreatingMenuItem_Then_ReturnsValidationError()
    {
        var result = MenuItem.Create("Soup", "Description", 10m, [], []);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("MenuItem.EmptyIngredients");
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_BlankIngredient_When_CreatingMenuItem_Then_ReturnsValidationError(string? ingredient)
    {
        var result = MenuItem.Create("Soup", "Description", 10m, ["Carrot", ingredient!], []);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("MenuItem.EmptyIngredients");
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public void Given_NullAllergens_When_CreatingMenuItem_Then_ReturnsValidationError()
    {
        var result = MenuItem.Create("Soup", "Description", 10m, ["Carrot"], null);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("MenuItem.NullAllergens");
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_BlankAllergen_When_CreatingMenuItem_Then_ReturnsValidationError(string? allergen)
    {
        var result = MenuItem.Create("Soup", "Description", 10m, ["Carrot"], ["Milk", allergen!]);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("MenuItem.EmptyAllergens");
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public void Given_NoAllergens_When_CreatingMenuItem_Then_AcceptsItem()
    {
        var result = MenuItem.Create("Soup", "Description", 10m, ["Carrot"], []);

        result.IsSuccess.Should().BeTrue();
        result.Value.Allergens.Should().BeEmpty();
    }

    [Fact]
    public void Given_InputArrays_When_ChangedAfterCreatingMenuItem_Then_ItemKeepsOriginalValues()
    {
        string[] ingredients = ["Flour"];
        string[] allergens = ["Gluten"];
        var item = MenuItem.Create("Bread", "Whole wheat", 5m, ingredients, allergens).Value;

        ingredients[0] = "Changed";
        allergens[0] = "Changed";

        item.Ingredients.Should().Equal("Flour");
        item.Allergens.Should().Equal("Gluten");
    }

    [Fact]
    public void Given_MenuItem_When_ModifyingIngredientsThroughListInterface_Then_ThrowsNotSupportedException()
    {
        var item = CreateItem();

        var act = () => ((IList<string>)item.Ingredients)[0] = "Changed";

        act.Should().Throw<NotSupportedException>();
    }

    [Fact]
    public void Given_MenuItem_When_ModifyingAllergensThroughListInterface_Then_ThrowsNotSupportedException()
    {
        var item = MenuItem.Create("Bread", "Whole wheat", 5m, ["Flour"], ["Gluten"]).Value;

        var act = () => ((IList<string>)item.Allergens)[0] = "Changed";

        act.Should().Throw<NotSupportedException>();
    }

    [Fact]
    public void Given_ValidDetails_When_UpdatingDetails_Then_ChangesNormalizedFields()
    {
        var item = CreateItem();

        var result = item.UpdateDetails("  New  ", "  Other description ", 9.999m);

        result.IsSuccess.Should().BeTrue();
        item.Name.Should().Be("New");
        item.Description.Should().Be("Other description");
        item.Price.Should().Be(10.00m);
    }

    [Fact]
    public void Given_NullDescription_When_UpdatingDetails_Then_StoresEmptyDescription()
    {
        var item = CreateItem();

        var result = item.UpdateDetails("New", null, 10m);

        result.IsSuccess.Should().BeTrue();
        item.Description.Should().BeEmpty();
    }

    [Theory]
    [InlineData("", 5, "MenuItem.EmptyTitle")]
    [InlineData("   ", 5, "MenuItem.EmptyTitle")]
    [InlineData("New", 0, "MenuItem.NormalizedPrice")]
    [InlineData("New", -1, "MenuItem.NormalizedPrice")]
    public void Given_InvalidDetails_When_UpdatingDetails_Then_ReturnsValidationErrorAndKeepsState(
        string name, int price, string expectedCode)
    {
        var item = CreateItem();

        var result = item.UpdateDetails(name, "New description", price);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(expectedCode);
        result.Error.Type.Should().Be(ErrorType.Validation);
        AssertOriginalDetails(item);
    }

    [Fact]
    public void Given_NameAboveMaximumLength_When_UpdatingDetails_Then_ReturnsValidationErrorAndKeepsState()
    {
        var item = CreateItem();

        var result = item.UpdateDetails(new string('a', MenuItem.MaxNameLength + 1), "New description", 5m);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("MenuItem.MaxNameLength");
        AssertOriginalDetails(item);
    }

    [Fact]
    public void Given_DescriptionAboveMaximumLength_When_UpdatingDetails_Then_ReturnsValidationErrorAndKeepsState()
    {
        var item = CreateItem();

        var result = item.UpdateDetails("New", new string('d', MenuItem.MaxDescriptionLength + 1), 5m);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("MenuItem.MaxDescriptionLength");
        AssertOriginalDetails(item);
    }

    private static MenuItem CreateItem() =>
        MenuItem.Create("Original", "Desc", 10m, ["Ingredient"], []).Value;

    private static void AssertOriginalDetails(MenuItem item)
    {
        item.Name.Should().Be("Original");
        item.Description.Should().Be("Desc");
        item.Price.Should().Be(10m);
    }
}
