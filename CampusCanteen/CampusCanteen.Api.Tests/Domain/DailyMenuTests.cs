using CampusCanteen.Api.Domain.DailyMenus;
using Xunit;

namespace CampusCanteen.Api.Tests.Domain;

public class DailyMenuTests
{
    [Fact]
    public void GivenValidMenuData_WhenConstructed_ThenSetsInitialValues()
    {
        var id = new Guid("a17c4e92-6b35-4d81-9f20-7a3c5e8b1d01");
        var date = new DateOnly(2026, 10, 20);
        var cutoff = new TimeOnly(10, 0);

        var menu = new DailyMenu(id, date, cutoff);

        Assert.Equal(id, menu.Id);
        Assert.Equal(date, menu.Date);
        Assert.Equal(cutoff, menu.OrderCutoff);
        Assert.False(menu.IsPublished);
        Assert.Empty(menu.Entries);
    }

    [Fact]
    public void GivenEmptyId_WhenConstructed_ThenThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            new DailyMenu(
                Guid.Empty,
                new DateOnly(2026, 10, 20),
                new TimeOnly(10, 0)
            ));
    }

    [Fact]
    public void GivenDefaultDate_WhenConstructed_ThenThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            new DailyMenu(
                new Guid("a17c4e92-6b35-4d81-9f20-7a3c5e8b1d01"),
                default,
                new TimeOnly(10, 0)
            ));
    }

    [Fact]
    public void GivenValidEntry_WhenAdded_ThenAddsEntryToMenu()
    {
        var menu = CreateMenu();
        var entry = CreateEntry();

        menu.AddEntry(entry);

        Assert.Single(menu.Entries);
        Assert.Equal(entry.Id, menu.Entries[0].Id);
    }

    [Fact]
    public void GivenDuplicateMenuItem_WhenEntryIsAdded_ThenThrowsInvalidOperationException()
    {
        var menu = CreateMenu();
        var menuItemId = new Guid("e4a63b19-82d7-4c05-bf31-6d9a2e7c3f03");

        var firstEntry = new DailyMenuEntry(
            new Guid("a17c4e92-6b35-4d81-9f20-7a3c5e8b1d01"), menuItemId, 20);

        var secondEntry = new DailyMenuEntry(
            new Guid("c9b26a54-1d87-43f0-a6e2-5b8d0c7f2a02"), menuItemId, 10);

        menu.AddEntry(firstEntry);

        Assert.Throws<InvalidOperationException>(() =>
            menu.AddEntry(secondEntry));

        Assert.Single(menu.Entries);
    }

    [Fact]
    public void GivenNullEntry_WhenAdded_ThenThrowsArgumentNullException()
    {
        var menu = CreateMenu();

        Assert.Throws<ArgumentNullException>(() =>
            menu.AddEntry(null!));
    }

    [Fact]
    public void GivenMenuWithEntries_WhenPublished_ThenMarksMenuAsPublished()
    {
        var menu = CreateMenu();
        menu.AddEntry(CreateEntry());

        menu.Publish();

        Assert.True(menu.IsPublished);
    }

    [Fact]
    public void GivenMenuWithoutEntries_WhenPublished_ThenThrowsInvalidOperationException()
    {
        var menu = CreateMenu();

        Assert.Throws<InvalidOperationException>(() =>
            menu.Publish());

        Assert.False(menu.IsPublished);
    }

    [Fact]
    public void GivenPublishedMenu_WhenPublishedAgain_ThenThrowsInvalidOperationException()
    {
        var menu = CreateMenu();
        menu.AddEntry(CreateEntry());
        menu.Publish();

        Assert.Throws<InvalidOperationException>(() =>
            menu.Publish());

        Assert.True(menu.IsPublished);
    }

    [Fact]
    public void GivenPublishedMenu_WhenPortionsAreReserved_ThenDecreasesEntryStock()
    {
        var menu = CreateMenu();
        var entry = CreateEntry();

        menu.AddEntry(entry);
        menu.Publish();

        menu.ReservePortions(entry.Id, 5);

        Assert.Equal(15, entry.AvailableStock);
        Assert.Equal(1, entry.Version);
    }

    [Fact]
    public void GivenUnpublishedMenu_WhenPortionsAreReserved_ThenThrowsInvalidOperationException()
    {
        var menu = CreateMenu();
        var entry = CreateEntry();
        menu.AddEntry(entry);

        Assert.Throws<InvalidOperationException>(() =>
            menu.ReservePortions(entry.Id, 5));

        Assert.Equal(20, entry.AvailableStock);
    }

    [Fact]
    public void GivenUnknownEntry_WhenPortionsAreReserved_ThenThrowsInvalidOperationException()
    {
        var menu = CreateMenu();
        menu.AddEntry(CreateEntry());
        menu.Publish();

        Assert.Throws<InvalidOperationException>(() =>
            menu.ReservePortions(new Guid("7d3a9c51-4e26-48b0-a572-1f8c6d2e9b99"), 5));
    }

    [Fact]
    public void GivenReservedPortions_WhenReleased_ThenRestoresEntryStock()
    {
        var menu = CreateMenu();
        var entry = CreateEntry();

        menu.AddEntry(entry);
        menu.Publish();
        menu.ReservePortions(entry.Id, 5);

        menu.ReleasePortions(entry.Id, 3);

        Assert.Equal(18, entry.AvailableStock);
        Assert.Equal(2, entry.Version);
    }

    [Fact]
    public void GivenUnknownEntry_WhenPortionsAreReleased_ThenThrowsInvalidOperationException()
    {
        var menu = CreateMenu();

        Assert.Throws<InvalidOperationException>(() =>
            menu.ReleasePortions(new Guid("7d3a9c51-4e26-48b0-a572-1f8c6d2e9b99"), 3));
    }

    [Fact]
    public void GivenPublishedMenuBeforeCutoff_WhenOrderAcceptanceIsChecked_ThenReturnsTrue()
    {
        var menu = CreateMenu();
        menu.AddEntry(CreateEntry());
        menu.Publish();

        var now = new DateTimeOffset(
            2026, 10, 20, 9, 30, 0,
            TimeSpan.FromHours(3)
        );

        Assert.True(menu.AcceptsOrders(now));
    }

    [Fact]
    public void GivenUnpublishedMenu_WhenOrderAcceptanceIsChecked_ThenReturnsFalse()
    {
        var menu = CreateMenu();

        var now = new DateTimeOffset(
            2026, 10, 20, 9, 30, 0,
            TimeSpan.FromHours(3)
        );

        Assert.False(menu.AcceptsOrders(now));
    }

    [Fact]
    public void GivenPublishedMenuAtCutoff_WhenOrderAcceptanceIsChecked_ThenReturnsFalse()
    {
        var menu = CreateMenu();
        menu.AddEntry(CreateEntry());
        menu.Publish();

        var now = new DateTimeOffset(
            2026, 10, 20, 10, 0, 0,
            TimeSpan.FromHours(3)
        );

        Assert.False(menu.AcceptsOrders(now));
    }

    [Fact]
    public void GivenPublishedMenuOnDifferentDate_WhenOrderAcceptanceIsChecked_ThenReturnsFalse()
    {
        var menu = CreateMenu();
        menu.AddEntry(CreateEntry());
        menu.Publish();

        var now = new DateTimeOffset(
            2026, 10, 21, 9, 0, 0,
            TimeSpan.FromHours(3)
        );

        Assert.False(menu.AcceptsOrders(now));
    }

    private static DailyMenu CreateMenu()
    {
        return new DailyMenu(
            new Guid("a17c4e92-6b35-4d81-9f20-7a3c5e8b1d01"),
            new DateOnly(2026, 10, 20),
            new TimeOnly(10, 0)
        );
    }

    private static DailyMenuEntry CreateEntry()
    {
        return new DailyMenuEntry(
            new Guid("c9b26a54-1d87-43f0-a6e2-5b8d0c7f2a02"),
            new Guid("e4a63b19-82d7-4c05-bf31-6d9a2e7c3f03"),
            20
        );
    }
}
