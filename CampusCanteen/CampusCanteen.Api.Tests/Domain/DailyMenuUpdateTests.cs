using CampusCanteen.Api.Domain.DailyMenus;

namespace CampusCanteen.Api.Tests.Domain;

public class DailyMenuUpdateTests
{
    [Fact]
    public void GivenValidUpdate_WhenMenuIsUpdated_ThenUpdatesDateCutoffAndEntries()
    {
        var menu = CreateMenu();
        var menuItemId = new Guid("e4a63b19-82d7-4c05-bf31-6d9a2e7c3f03");
        var entries = new[] { (menuItemId, 15) };
        var newDate = new DateOnly(2026, 10, 21);
        var newCutoff = new TimeOnly(11, 30);

        menu.UpdateMenu(newDate, newCutoff, entries);

        Assert.Equal(newDate, menu.Date);
        Assert.Equal(newCutoff, menu.OrderCutoff);
        var entry = Assert.Single(menu.Entries);
        Assert.Equal(menuItemId, entry.MenuItemId);
        Assert.Equal(15, entry.InitialStock);
        Assert.Equal(15, entry.AvailableStock);
    }

    [Fact]
    public void GivenEntriesOmittedFromUpdate_WhenMenuIsUpdated_ThenRemovesThoseEntries()
    {
        var menu = CreateMenu();
        var firstItemId = new Guid("e4a63b19-82d7-4c05-bf31-6d9a2e7c3f03");
        var secondItemId = new Guid("5f8d2c71-a943-46e0-b135-9c7a4d6e8f04");

        menu.UpdateMenu(
            menu.Date,
            menu.OrderCutoff,
            new[] { (firstItemId, 10), (secondItemId, 20) });

        menu.UpdateMenu(
            menu.Date,
            menu.OrderCutoff,
            new[] { (secondItemId, 25) });

        var entry = Assert.Single(menu.Entries);
        Assert.Equal(secondItemId, entry.MenuItemId);
        Assert.Equal(25, entry.InitialStock);
    }

    [Fact]
    public void GivenUnpublishedMenuAndEmptyEntries_WhenMenuIsUpdated_ThenClearsEntries()
    {
        var menu = CreateMenu();
        menu.AddEntry(CreateEntry());

        menu.UpdateMenu(
            menu.Date,
            menu.OrderCutoff,
            Array.Empty<(Guid MenuItemId, int InitialStock)>());

        Assert.Empty(menu.Entries);
    }

    [Fact]
    public void GivenNullEntries_WhenMenuIsUpdated_ThenThrowsArgumentNullException()
    {
        var menu = CreateMenu();

        Assert.Throws<ArgumentNullException>(() =>
            menu.UpdateMenu(menu.Date, menu.OrderCutoff, null!));
    }

    [Fact]
    public void GivenEmptyMenuItemId_WhenMenuIsUpdated_ThenThrowsArgumentException()
    {
        var menu = CreateMenu();

        Assert.Throws<ArgumentException>(() =>
            menu.UpdateMenu(
                menu.Date,
                menu.OrderCutoff,
                new[] { (Guid.Empty, 10) }));

        Assert.Empty(menu.Entries);
    }

    [Fact]
    public void GivenNegativeStock_WhenMenuIsUpdated_ThenThrowsArgumentOutOfRangeException()
    {
        var menu = CreateMenu();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            menu.UpdateMenu(
                menu.Date,
                menu.OrderCutoff,
                new[] { (new Guid("e4a63b19-82d7-4c05-bf31-6d9a2e7c3f03"), -1) }));

        Assert.Empty(menu.Entries);
    }

    [Fact]
    public void GivenDuplicateMenuItem_WhenMenuIsUpdated_ThenThrowsInvalidOperationException()
    {
        var menu = CreateMenu();
        var menuItemId = new Guid("e4a63b19-82d7-4c05-bf31-6d9a2e7c3f03");

        Assert.Throws<InvalidOperationException>(() =>
            menu.UpdateMenu(
                menu.Date,
                menu.OrderCutoff,
                new[] { (menuItemId, 10), (menuItemId, 20) }));

        Assert.Empty(menu.Entries);
    }

    [Fact]
    public void GivenIncreasedStock_WhenMenuIsUpdated_ThenPreservesReservedPortions()
    {
        var menu = CreateMenu();
        var entry = CreateEntry(stock: 20);
        menu.AddEntry(entry);
        menu.Publish();
        menu.ReservePortions(entry.Id, 5);

        menu.UpdateMenu(
            menu.Date,
            menu.OrderCutoff,
            new[] { (entry.MenuItemId, 30) });

        var updatedEntry = Assert.Single(menu.Entries);
        Assert.Equal(30, updatedEntry.InitialStock);
        Assert.Equal(25, updatedEntry.AvailableStock);
        Assert.Equal(5, updatedEntry.ReservedCount);
        Assert.Equal(2, updatedEntry.Version);
    }

    [Fact]
    public void GivenNewStockEqualToReservedPortions_WhenMenuIsUpdated_ThenAllowsZeroAvailableStock()
    {
        var menu = CreateMenu();
        var entry = CreateEntry(stock: 20);
        menu.AddEntry(entry);
        menu.Publish();
        menu.ReservePortions(entry.Id, 5);

        menu.UpdateMenu(
            menu.Date,
            menu.OrderCutoff,
            new[] { (entry.MenuItemId, 5) });

        var updatedEntry = Assert.Single(menu.Entries);
        Assert.Equal(5, updatedEntry.InitialStock);
        Assert.Equal(0, updatedEntry.AvailableStock);
        Assert.Equal(5, updatedEntry.ReservedCount);
    }

    [Fact]
    public void GivenNewStockBelowReservedPortions_WhenMenuIsUpdated_ThenThrowsAndPreservesMenu()
    {
        var menu = CreateMenu();
        var entry = CreateEntry(stock: 20);
        menu.AddEntry(entry);
        menu.Publish();
        menu.ReservePortions(entry.Id, 5);
        var originalDate = menu.Date;

        Assert.Throws<InvalidOperationException>(() =>
            menu.UpdateMenu(
                new DateOnly(2026, 10, 21),
                new TimeOnly(11, 0),
                new[] { (entry.MenuItemId, 4) }));

        Assert.Equal(originalDate, menu.Date);
        Assert.Equal(20, entry.InitialStock);
        Assert.Equal(15, entry.AvailableStock);
        Assert.Equal(1, entry.Version);
    }

    [Fact]
    public void GivenEntryWithReservedPortions_WhenMenuIsUpdatedWithoutEntry_ThenRejectsUpdate()
    {
        var menu = CreateMenu();
        var entry = CreateEntry(stock: 20);
        menu.AddEntry(entry);
        menu.Publish();
        menu.ReservePortions(entry.Id, 5);

        Assert.Throws<InvalidOperationException>(() =>
            menu.UpdateMenu(
                menu.Date,
                menu.OrderCutoff,
                Array.Empty<(Guid MenuItemId, int InitialStock)>()));

        Assert.Single(menu.Entries);
        Assert.Equal(15, entry.AvailableStock);
    }

    [Fact]
    public void GivenPublishedMenu_WhenUpdatedWithoutEntries_ThenRejectsUpdate()
    {
        var menu = CreateMenu();
        menu.AddEntry(CreateEntry());
        menu.Publish();

        Assert.Throws<InvalidOperationException>(() =>
            menu.UpdateMenu(
                menu.Date,
                menu.OrderCutoff,
                Array.Empty<(Guid MenuItemId, int InitialStock)>()));
    }

    [Fact]
    public void GivenPublishedMenu_WhenDateIsChanged_ThenRejectsUpdate()
    {
        var menu = CreateMenu();
        var entry = CreateEntry();
        menu.AddEntry(entry);
        menu.Publish();
        var originalDate = menu.Date;

        Assert.Throws<InvalidOperationException>(() =>
            menu.UpdateMenu(
                new DateOnly(2026, 10, 21),
                menu.OrderCutoff,
                new[] { (entry.MenuItemId, entry.InitialStock) }));

        Assert.Equal(originalDate, menu.Date);
    }

    private static DailyMenu CreateMenu()
    {
        return new DailyMenu(
            new Guid("a17c4e92-6b35-4d81-9f20-7a3c5e8b1d01"),
            new DateOnly(2026, 10, 20),
            new TimeOnly(10, 0));
    }

    private static DailyMenuEntry CreateEntry(int stock = 20)
    {
        return new DailyMenuEntry(
            new Guid("c9b26a54-1d87-43f0-a6e2-5b8d0c7f2a02"),
            new Guid("e4a63b19-82d7-4c05-bf31-6d9a2e7c3f03"),
            stock);
    }
}