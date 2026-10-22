using CampusCanteen.Api.Domain.DailyMenus;
using Xunit;

namespace CampusCanteen.Api.Tests.Domain;

public class DailyMenuEntryTests
{
    [Fact]
    public void GivenValidData_WhenCreatingDailyMenuEntry_ThenSetsInitialValues()
    {
        var menuItemId = new Guid("b8c9d0e1-f2a3-44c5-86d7-e8f9a0b1c2d3");

        var entry = new DailyMenuEntry(menuItemId, 20);

        Assert.NotEqual(Guid.Empty, entry.Id);
        Assert.Equal(menuItemId, entry.MenuItemId);
        Assert.Equal(20, entry.InitialStock);
        Assert.Equal(20, entry.AvailableStock);
        Assert.Equal(0, entry.Version);
    }

    [Fact]
    public void GivenEmptyMenuItemId_WhenCreatingDailyMenuEntry_ThenThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            new DailyMenuEntry(Guid.Empty, 20));
    }

    [Fact]
    public void GivenNegativeStock_WhenCreatingDailyMenuEntry_ThenThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new DailyMenuEntry(new Guid("c9b26a54-1d87-43f0-a6e2-5b8d0c7f2a02"), -1));
    }

    [Fact]
    public void GivenSufficientStock_WhenReservingPortions_ThenDecreasesAvailableStock()
    {
        var entry = CreateEntry(20);

        entry.Reserve(5);

        Assert.Equal(15, entry.AvailableStock);
        Assert.Equal(20, entry.InitialStock);
        Assert.Equal(1, entry.Version);
    }

    [Fact]
    public void GivenInsufficientStock_WhenReservingPortions_ThenThrowsInvalidOperationException()
    {
        var entry = CreateEntry(20);

        Assert.Throws<InvalidOperationException>(() =>
            entry.Reserve(25));

        Assert.Equal(20, entry.AvailableStock);
        Assert.Equal(0, entry.Version);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void GivenInvalidQuantity_WhenReservingPortions_ThenThrowsArgumentException(int quantity)
    {
        var entry = CreateEntry(20);

        Assert.Throws<ArgumentException>(() =>
            entry.Reserve(quantity));

        Assert.Equal(20, entry.AvailableStock);
        Assert.Equal(0, entry.Version);
    }

    [Fact]
    public void GivenReservedPortions_WhenReleasingPortions_ThenIncreasesAvailableStock()
    {
        var entry = CreateEntry(20);
        entry.Reserve(5);

        entry.Release(3);

        Assert.Equal(18, entry.AvailableStock);
        Assert.Equal(20, entry.InitialStock);
        Assert.Equal(2, entry.Version);
    }

    [Fact]
    public void GivenQuantityExceedingReservedPortions_WhenReleasingPortions_ThenThrowsInvalidOperationException()
    {
        var entry = CreateEntry(20);
        entry.Reserve(5);

        Assert.Throws<InvalidOperationException>(() =>
            entry.Release(8));

        Assert.Equal(15, entry.AvailableStock);
        Assert.Equal(1, entry.Version);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public void GivenInvalidQuantity_WhenReleasingPortions_ThenThrowsArgumentException(int quantity)
    {
        var entry = CreateEntry(20);
        entry.Reserve(5);

        Assert.Throws<ArgumentException>(() =>
            entry.Release(quantity));

        Assert.Equal(15, entry.AvailableStock);
        Assert.Equal(1, entry.Version);
    }

    private static DailyMenuEntry CreateEntry(int stock)
    {
        return new DailyMenuEntry(new Guid("c9b26a54-1d87-43f0-a6e2-5b8d0c7f2a02"), stock);
    }
}
