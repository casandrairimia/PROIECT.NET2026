using CampusCanteen.Api.Domain.MenuItems;
using Xunit;

namespace CampusCanteen.Api.Tests.Domain;

public class MenuItemTests
{
    [Fact]
    public void GivenPaddedText_WhenCreatingMenuItem_ThenTrimsTextAndSetsValues()
    {
        var item = MenuItem.Create("  Ciorbă  ", "  Cu smântână ", 12.5m, ["Ingredient"], []).Value;

        Assert.NotEqual(Guid.Empty, item.Id);
        Assert.Equal("Ciorbă", item.Name);
        Assert.Equal("Cu smântână", item.Description);
        Assert.Equal(12.5m, item.Price);
    }

    [Fact]
    public void GivenMenuItem_WhenUpdatingDetails_ThenChangesAllFields()
    {
        var item = CreateItem();

        Assert.True(item.UpdateDetails("  Nou  ", "Altă descriere", 9.999m).IsSuccess);

        Assert.Equal("Nou", item.Name);
        Assert.Equal("Altă descriere", item.Description);
        Assert.Equal(10.00m, item.Price);
    }

    [Fact]
    public void GivenNullDescription_WhenUpdatingMenuItem_ThenStoresEmptyString()
    {
        var item = CreateItem();

        Assert.True(item.UpdateDetails("Nou", null, 10m).IsSuccess);

        Assert.Equal(string.Empty, item.Description);
    }

    [Theory]
    [InlineData("", "d", 5)]
    [InlineData("   ", "d", 5)]
    [InlineData("ok", "d", 0)]
    [InlineData("ok", "d", -1)]
    public void GivenInvalidData_WhenUpdatingMenuItem_ThenThrowsAndKeepsState(
        string name, string description, decimal price)
    {
        var item = CreateItem();

        Assert.True((item.UpdateDetails(name, description, price)).IsFailure);

        Assert.Equal("Original", item.Name);
        Assert.Equal("Desc", item.Description);
        Assert.Equal(10m, item.Price);
    }

    [Fact]
    public void GivenTooLongName_WhenUpdatingMenuItem_ThenThrowsArgumentException()
    {
        var item = CreateItem();

        var result = item.UpdateDetails(new string('a', MenuItem.MaxNameLength + 1), "d", 5m);
        Assert.True(result.IsFailure);
        Assert.Equal("MenuItem.MaxNameLength", result.Error.Code);

        Assert.Equal("Original", item.Name);
    }

    private static MenuItem CreateItem()
    {
        return MenuItem.Create("Original", "Desc", 10m, ["Ingredient"], []).Value;
    }
}
