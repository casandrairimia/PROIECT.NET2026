using CampusCanteen.Api.Domain.MenuItems;
using Xunit;

namespace CampusCanteen.Api.Tests.Domain;

public class MenuItemTests
{
    [Fact]
    public void Create_ShouldSetValues_AndTrimText()
    {
        var id = Guid.NewGuid();

        var item = MenuItem.Create(id, "  Ciorbă  ", "  Cu smântână ", 12.5m, ["Ingredient"], []);

        Assert.True(item.IsSuccess);
        Assert.Equal(id, item.Value!.Id);
        Assert.Equal("Ciorbă", item.Value!.Name);
        Assert.Equal("Cu smântână", item.Value!.Description);
        Assert.Equal(12.5m, item.Value!.Price);
    }

    [Fact]
    public void Create_WithEmptyId_ShouldReturnFailure()
    {
        var result = MenuItem.Create(Guid.Empty, "Ciorbă", "Desc", 10m, ["Ingredient"], []);
        Assert.True(result.IsFailure);
        Assert.Equal("MenuItem.EmptyId", result.Error.Code);
    }

    [Fact]
    public void UpdateDetails_ShouldChangeAllFields()
    {
        var item = CreateItem();

        Assert.True(item.UpdateDetails("  Nou  ", "Altă descriere", 9.999m).IsSuccess);

        Assert.Equal("Nou", item.Name);
        Assert.Equal("Altă descriere", item.Description);
        Assert.Equal(10.00m, item.Price);
    }

    [Fact]
    public void UpdateDetails_WithNullDescription_ShouldStoreEmptyString()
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
    public void UpdateDetails_WithInvalidData_ShouldReturnFailure_AndKeepState(
        string name, string description, decimal price)
    {
        var item = CreateItem();

        Assert.True(item.UpdateDetails(name, description, price).IsFailure);

        Assert.Equal("Original", item.Name);
        Assert.Equal("Desc", item.Description);
        Assert.Equal(10m, item.Price);
    }

    [Fact]
    public void UpdateDetails_WithTooLongName_ShouldReturnFailure()
    {
        var item = CreateItem();

        var result = item.UpdateDetails(new string('a', MenuItem.MaxNameLength + 1), "d", 5m);
        Assert.True(result.IsFailure);
        Assert.Equal("MenuItem.MaxNameLength", result.Error.Code);

        Assert.Equal("Original", item.Name);
    }

    private static MenuItem CreateItem()
    {
        return MenuItem.Create(Guid.NewGuid(), "Original", "Desc", 10m, ["Ingredient"], []).Value!;
    }
}
