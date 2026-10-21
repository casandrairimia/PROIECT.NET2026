using CampusCanteen.Api.Domain.DailyMenus;
using Xunit;

namespace CampusCanteen.Api.Tests.Domain;

public class DailyMenuTests
{
    [Fact]
    public void Constructor_ShouldSetInitialValues()
    {
        var id = Guid.NewGuid();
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
    public void Constructor_WithEmptyId_ShouldThrowException()
    {
        Assert.Throws<ArgumentException>(() =>
            new DailyMenu(
                Guid.Empty,
                new DateOnly(2026, 10, 20),
                new TimeOnly(10, 0)
            ));
    }

    [Fact]
    public void Constructor_WithDefaultDate_ShouldThrowException()
    {
        Assert.Throws<ArgumentException>(() =>
            new DailyMenu(
                Guid.NewGuid(),
                default,
                new TimeOnly(10, 0)
            ));
    }

    [Fact]
    public void AddEntry_ShouldAddEntryToMenu()
    {
        var menu = CreateMenu();
        var entry = CreateEntry();

        menu.AddEntry(entry);

        Assert.Single(menu.Entries);
        Assert.Equal(entry.Id, menu.Entries[0].Id);
    }

    [Fact]
    public void AddEntry_WithDuplicateMenuItem_ShouldThrowException()
    {
        var menu = CreateMenu();
        var menuItemId = Guid.NewGuid();

        var firstEntry = new DailyMenuEntry(
            Guid.NewGuid(), menuItemId, 20);

        var secondEntry = new DailyMenuEntry(
            Guid.NewGuid(), menuItemId, 10);

        menu.AddEntry(firstEntry);

        Assert.Throws<InvalidOperationException>(() =>
            menu.AddEntry(secondEntry));

        Assert.Single(menu.Entries);
    }

    [Fact]
    public void AddEntry_WithNull_ShouldThrowException()
    {
        var menu = CreateMenu();

        Assert.Throws<ArgumentNullException>(() =>
            menu.AddEntry(null!));
    }

    [Fact]
    public void Publish_WithEntries_ShouldPublishMenu()
    {
        var menu = CreateMenu();
        menu.AddEntry(CreateEntry());

        menu.Publish();

        Assert.True(menu.IsPublished);
    }

    [Fact]
    public void Publish_WithoutEntries_ShouldThrowException()
    {
        var menu = CreateMenu();

        Assert.Throws<InvalidOperationException>(() =>
            menu.Publish());

        Assert.False(menu.IsPublished);
    }

    [Fact]
    public void Publish_AlreadyPublished_ShouldThrowException()
    {
        var menu = CreateMenu();
        menu.AddEntry(CreateEntry());
        menu.Publish();

        Assert.Throws<InvalidOperationException>(() =>
            menu.Publish());

        Assert.True(menu.IsPublished);
    }

    [Fact]
    public void ReservePortions_ShouldDecreaseEntryStock()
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
    public void ReservePortions_WhenMenuIsUnpublished_ShouldThrowException()
    {
        var menu = CreateMenu();
        var entry = CreateEntry();
        menu.AddEntry(entry);

        Assert.Throws<InvalidOperationException>(() =>
            menu.ReservePortions(entry.Id, 5));

        Assert.Equal(20, entry.AvailableStock);
    }

    [Fact]
    public void ReservePortions_WithUnknownEntry_ShouldThrowException()
    {
        var menu = CreateMenu();
        menu.AddEntry(CreateEntry());
        menu.Publish();

        Assert.Throws<InvalidOperationException>(() =>
            menu.ReservePortions(Guid.NewGuid(), 5));
    }

    [Fact]
    public void ReleasePortions_ShouldRestoreEntryStock()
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
    public void ReleasePortions_WithUnknownEntry_ShouldThrowException()
    {
        var menu = CreateMenu();

        Assert.Throws<InvalidOperationException>(() =>
            menu.ReleasePortions(Guid.NewGuid(), 3));
    }

    [Fact]
    public void AcceptsOrders_WhenPublishedBeforeCutoff_ShouldReturnTrue()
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
    public void AcceptsOrders_WhenUnpublished_ShouldReturnFalse()
    {
        var menu = CreateMenu();

        var now = new DateTimeOffset(
            2026, 10, 20, 9, 30, 0,
            TimeSpan.FromHours(3)
        );

        Assert.False(menu.AcceptsOrders(now));
    }

    [Fact]
    public void AcceptsOrders_AtCutoff_ShouldReturnFalse()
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
    public void AcceptsOrders_OnDifferentDate_ShouldReturnFalse()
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
            Guid.NewGuid(),
            new DateOnly(2026, 10, 20),
            new TimeOnly(10, 0)
        );
    }

    private static DailyMenuEntry CreateEntry()
    {
        return new DailyMenuEntry(
            Guid.NewGuid(),
            Guid.NewGuid(),
            20
        );
    }
}
