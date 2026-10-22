using CampusCanteen.Api.Domain.MenuItems;
using Xunit;

namespace CampusCanteen.Api.Tests.Domain;

public class MenuItemTests
{
    [Fact]
    public void GivenTextWithWhitespace_WhenConstructed_ThenTrimsTextAndSetsValues()
    {
        var id = new Guid("a17c4e92-6b35-4d81-9f20-7a3c5e8b1d01");

        var item = new MenuItem(id, "  Ciorbă  ", "  Cu smântână ", 12.5m, ["Ingredient"], []);

        Assert.Equal(id, item.Id);
        Assert.Equal("Ciorbă", item.Name);
        Assert.Equal("Cu smântână", item.Description);
        Assert.Equal(12.5m, item.Price);
    }

    [Fact]
    public void GivenEmptyId_WhenConstructed_ThenThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            new MenuItem(Guid.Empty, "Ciorbă", "Desc", 10m, ["Ingredient"], []));
    }

    [Fact]
    public void GivenValidDetails_WhenUpdated_ThenChangesAllFields()
    {
        var item = CreateItem();

        item.UpdateDetails("  Nou  ", "Altă descriere", 9.999m);

        Assert.Equal("Nou", item.Name);
        Assert.Equal("Altă descriere", item.Description);
        Assert.Equal(10.00m, item.Price);
    }

    [Fact]
    public void GivenNullDescription_WhenDetailsAreUpdated_ThenStoresEmptyString()
    {
        var item = CreateItem();

        item.UpdateDetails("Nou", null!, 10m);

        Assert.Equal(string.Empty, item.Description);
    }

    [Theory]
    [InlineData("", "d", 5)]
    [InlineData("   ", "d", 5)]
    [InlineData("ok", "d", 0)]
    [InlineData("ok", "d", -1)]
    public void GivenInvalidDetails_WhenUpdated_ThenThrowsAndKeepsState(
        string name, string description, decimal price)
    {
        var item = CreateItem();

        Assert.Throws<ArgumentException>(() =>
            item.UpdateDetails(name, description, price));

        Assert.Equal("Original", item.Name);
        Assert.Equal("Desc", item.Description);
        Assert.Equal(10m, item.Price);
    }

    [Fact]
    public void GivenTooLongName_WhenDetailsAreUpdated_ThenThrowsArgumentException()
    {
        var item = CreateItem();

        Assert.Throws<ArgumentException>(() =>
            item.UpdateDetails(new string('a', MenuItem.MaxNameLength + 1), "d", 5m));

        Assert.Equal("Original", item.Name);
    }

    private static MenuItem CreateItem()
    {
        return new MenuItem(
            new Guid("a17c4e92-6b35-4d81-9f20-7a3c5e8b1d01"),
            "Original", "Desc", 10m, ["Ingredient"], []);
    }
}