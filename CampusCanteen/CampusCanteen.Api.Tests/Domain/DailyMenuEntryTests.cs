using CampusCanteen.Api.Domain.DailyMenus;
using Xunit;

namespace CampusCanteen.Api.Tests.Domain;

public class DailyMenuEntryTests
{
    [Fact]
    public void Create_ShouldSetInitialValues()
    {
        var menuItemId = new Guid("b8c9d0e1-f2a3-44c5-86d7-e8f9a0b1c2d3");

        var entry = DailyMenuEntry.Create(entryId, menuItemId, 20).Value!;

        Assert.NotEqual(Guid.Empty, entry.Id);
        Assert.Equal(menuItemId, entry.MenuItemId);
        Assert.Equal(20, entry.InitialStock);
        Assert.Equal(20, entry.AvailableStock);
        Assert.Equal(0, entry.Version);
    }

    [Fact]
    public void Create_WithEmptyEntryId_ShouldReturnFailure()
    {
        Assert.True((DailyMenuEntry.Create(Guid.Empty, Guid.NewGuid(), 20)).IsFailure);
    }

    [Fact]
    public void Create_WithEmptyMenuItemId_ShouldReturnFailure()
    {
        Assert.True((DailyMenuEntry.Create(Guid.NewGuid(), Guid.Empty, 20)).IsFailure);
    }

    [Fact]
    public void Create_WithNegativeStock_ShouldReturnFailure()
    {
        Assert.True((DailyMenuEntry.Create(Guid.NewGuid(), Guid.NewGuid(), -1)).IsFailure);
    }

    [Fact]
    public void Reserve_ShouldDecreaseAvailableStock()
    {
        var entry = CreateEntry(20);

        entry.Reserve(5);

        Assert.Equal(15, entry.AvailableStock);
        Assert.Equal(20, entry.InitialStock);
        Assert.Equal(1, entry.Version);
    }

    [Fact]
    public void Reserve_WhenStockIsInsufficient_ShouldReturnFailure()
    {
        var entry = CreateEntry(20);

        Assert.True((entry.Reserve(25)).IsFailure);

        Assert.Equal(20, entry.AvailableStock);
        Assert.Equal(0, entry.Version);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Reserve_WithInvalidQuantity_ShouldReturnFailure(int quantity)
    {
        var entry = CreateEntry(20);

        Assert.True((entry.Reserve(quantity)).IsFailure);

        Assert.Equal(20, entry.AvailableStock);
        Assert.Equal(0, entry.Version);
    }

    [Fact]
    public void Release_ShouldIncreaseAvailableStock()
    {
        var entry = CreateEntry(20);
        entry.Reserve(5);

        entry.Release(3);

        Assert.Equal(18, entry.AvailableStock);
        Assert.Equal(20, entry.InitialStock);
        Assert.Equal(2, entry.Version);
    }

    [Fact]
    public void Release_WhenQuantityExceedsReserved_ShouldReturnFailure()
    {
        var entry = CreateEntry(20);
        entry.Reserve(5);

        Assert.True((entry.Release(8)).IsFailure);

        Assert.Equal(15, entry.AvailableStock);
        Assert.Equal(1, entry.Version);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public void Release_WithInvalidQuantity_ShouldReturnFailure(int quantity)
    {
        var entry = CreateEntry(20);
        entry.Reserve(5);

        Assert.True((entry.Release(quantity)).IsFailure);

        Assert.Equal(15, entry.AvailableStock);
        Assert.Equal(1, entry.Version);
    }

    private static DailyMenuEntry CreateEntry(int stock)
    {
        return DailyMenuEntry.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            stock
        ).Value!;
    }
}
