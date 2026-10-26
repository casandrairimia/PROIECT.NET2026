using CampusCanteen.Api.Domain.DailyMenus;
using Xunit;

namespace CampusCanteen.Api.Tests.Domain;

public class DailyMenuTests
{
    [Fact]
    public void GivenValidData_WhenCreatingDailyMenu_ThenSetsInitialValues()
    {
        var date = new DateOnly(2026, 10, 20);
        var cutoff = new TimeOnly(10, 0);

        var menu = DailyMenu.Create(date, cutoff).Value;

        Assert.NotEqual(Guid.Empty, menu.Id);
        Assert.Equal(date, menu.Date);
        Assert.Equal(cutoff, menu.OrderCutoff);
        Assert.False(menu.IsPublished);
        Assert.Empty(menu.Entries);
    }

    [Fact]
    public void GivenDefaultDate_WhenCreatingDailyMenu_ThenThrowsArgumentException()
    {
        Assert.True((DailyMenu.Create(
                default,
                new TimeOnly(10, 0)
            )).IsFailure);
    }

    [Fact]
    public void GivenDailyMenuAndEntry_WhenAddingEntry_ThenAddsEntryToMenu()
    {
        var menu = CreateMenu();
        var entry = CreateEntry();

        menu.AddEntry(entry);

        Assert.Single(menu.Entries);
        Assert.Equal(entry.Id, menu.Entries[0].Id);
    }

    [Fact]
    public void GivenDuplicateMenuItem_WhenAddingEntry_ThenThrowsInvalidOperationException()
    {
        var menu = CreateMenu();
        var menuItemId = new Guid("e4a63b19-82d7-4c05-bf31-6d9a2e7c3f03");

        var firstEntry = DailyMenuEntry.Create(menuItemId, 20).Value;

        var secondEntry = DailyMenuEntry.Create(menuItemId, 10).Value;

        menu.AddEntry(firstEntry);

        Assert.True((menu.AddEntry(secondEntry)).IsFailure);

        Assert.Single(menu.Entries);
    }

    [Fact]
    public void GivenNullEntry_WhenAddingEntry_ThenThrowsArgumentNullException()
    {
        var menu = CreateMenu();

        Assert.True((menu.AddEntry(null!)).IsFailure);
    }

    [Fact]
    public void GivenMenuWithEntries_WhenPublishing_ThenPublishesMenu()
    {
        var menu = CreateMenu();
        menu.AddEntry(CreateEntry());

        menu.Publish();

        Assert.True(menu.IsPublished);
    }

    [Fact]
    public void GivenMenuWithoutEntries_WhenPublishing_ThenThrowsInvalidOperationException()
    {
        var menu = CreateMenu();

        Assert.True((menu.Publish()).IsFailure);

        Assert.False(menu.IsPublished);
    }

    [Fact]
    public void GivenAlreadyPublishedMenu_WhenPublishing_ThenThrowsInvalidOperationException()
    {
        var menu = CreateMenu();
        menu.AddEntry(CreateEntry());
        menu.Publish();

        Assert.True((menu.Publish()).IsFailure);

        Assert.True(menu.IsPublished);
    }

    [Fact]
    public void GivenPublishedMenu_WhenReservingPortions_ThenDecreasesEntryStock()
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
    public void GivenUnpublishedMenu_WhenReservingPortions_ThenThrowsInvalidOperationException()
    {
        var menu = CreateMenu();
        var entry = CreateEntry();
        menu.AddEntry(entry);

        Assert.True((menu.ReservePortions(entry.Id, 5)).IsFailure);

        Assert.Equal(20, entry.AvailableStock);
    }

    [Fact]
    public void GivenUnknownEntry_WhenReservingPortions_ThenThrowsInvalidOperationException()
    {
        var menu = CreateMenu();
        menu.AddEntry(CreateEntry());
        menu.Publish();

        Assert.True((menu.ReservePortions(new Guid("7d3a9c51-4e26-48b0-a572-1f8c6d2e9b99"), 5)).IsFailure);
    }

    [Fact]
    public void GivenReservedPortions_WhenReleasingPortions_ThenRestoresEntryStock()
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
    public void GivenUnknownEntry_WhenReleasingPortions_ThenThrowsInvalidOperationException()
    {
        var menu = CreateMenu();

        Assert.True((menu.ReleasePortions(new Guid("7d3a9c51-4e26-48b0-a572-1f8c6d2e9b99"), 3)).IsFailure);
    }

    [Fact]
    public void GivenPublishedMenuBeforeCutoff_WhenCheckingOrderAcceptance_ThenReturnsTrue()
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
    public void GivenUnpublishedMenu_WhenCheckingOrderAcceptance_ThenReturnsFalse()
    {
        var menu = CreateMenu();

        var now = new DateTimeOffset(
            2026, 10, 20, 9, 30, 0,
            TimeSpan.FromHours(3)
        );

        Assert.False(menu.AcceptsOrders(now));
    }

    [Fact]
    public void GivenPublishedMenuAtCutoff_WhenCheckingOrderAcceptance_ThenReturnsFalse()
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
    public void GivenPublishedMenuOnDifferentDate_WhenCheckingOrderAcceptance_ThenReturnsFalse()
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
        return DailyMenu.Create(new DateOnly(2026, 10, 20), new TimeOnly(10, 0)).Value;
    }

    private static DailyMenuEntry CreateEntry()
    {
        return DailyMenuEntry.Create(new Guid("e4a63b19-82d7-4c05-bf31-6d9a2e7c3f03"), 20).Value;
    }
}
