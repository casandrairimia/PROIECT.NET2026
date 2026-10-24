using CampusCanteen.Api.Domain.DailyMenus;
using Xunit;

namespace CampusCanteen.Api.Tests.Domain;

public class DailyMenuTests
{
    [Fact]
    public void Create_ShouldSetInitialValues()
    {
        var date = new DateOnly(2026, 10, 20);
        var cutoff = new TimeOnly(10, 0);

        var menu = DailyMenu.Create(id, date, cutoff).Value!;

        Assert.NotEqual(Guid.Empty, menu.Id);
        Assert.Equal(date, menu.Date);
        Assert.Equal(cutoff, menu.OrderCutoff);
        Assert.False(menu.IsPublished);
        Assert.Empty(menu.Entries);
    }

    [Fact]
    public void Create_WithEmptyId_ShouldReturnFailure()
    {
        Assert.True((DailyMenu.Create(
                Guid.Empty,
                new DateOnly(2026, 10, 20),
                new TimeOnly(10, 0)
            )).IsFailure);
    }

    [Fact]
    public void Create_WithDefaultDate_ShouldReturnFailure()
    {
        Assert.True((DailyMenu.Create(
                Guid.NewGuid(),
                default,
                new TimeOnly(10, 0)
            )).IsFailure);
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
    public void AddEntry_WithDuplicateMenuItem_ShouldReturnFailure()
    {
        var menu = CreateMenu();
        var menuItemId = new Guid("e4a63b19-82d7-4c05-bf31-6d9a2e7c3f03");

        var firstEntry = DailyMenuEntry.Create(
            Guid.NewGuid(), menuItemId, 20).Value!;

        var secondEntry = DailyMenuEntry.Create(
            Guid.NewGuid(), menuItemId, 10).Value!;

        menu.AddEntry(firstEntry);

        Assert.True((menu.AddEntry(secondEntry)).IsFailure);

        Assert.Single(menu.Entries);
    }

    [Fact]
    public void AddEntry_WithNull_ShouldReturnFailure()
    {
        var menu = CreateMenu();

        Assert.True((menu.AddEntry(null!)).IsFailure);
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
    public void Publish_WithoutEntries_ShouldReturnFailure()
    {
        var menu = CreateMenu();

        Assert.True((menu.Publish()).IsFailure);

        Assert.False(menu.IsPublished);
    }

    [Fact]
    public void Publish_AlreadyPublished_ShouldReturnFailure()
    {
        var menu = CreateMenu();
        menu.AddEntry(CreateEntry());
        menu.Publish();

        Assert.True((menu.Publish()).IsFailure);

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
    public void ReservePortions_WhenMenuIsUnpublished_ShouldReturnFailure()
    {
        var menu = CreateMenu();
        var entry = CreateEntry();
        menu.AddEntry(entry);

        Assert.True((menu.ReservePortions(entry.Id, 5)).IsFailure);

        Assert.Equal(20, entry.AvailableStock);
    }

    [Fact]
    public void ReservePortions_WithUnknownEntry_ShouldReturnFailure()
    {
        var menu = CreateMenu();
        menu.AddEntry(CreateEntry());
        menu.Publish();

        Assert.True((menu.ReservePortions(Guid.NewGuid(), 5)).IsFailure);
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
    public void ReleasePortions_WithUnknownEntry_ShouldReturnFailure()
    {
        var menu = CreateMenu();

        Assert.True((menu.ReleasePortions(Guid.NewGuid(), 3)).IsFailure);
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
        return DailyMenu.Create(
            Guid.NewGuid(),
            new DateOnly(2026, 10, 20),
            new TimeOnly(10, 0)
        ).Value!;
    }

    private static DailyMenuEntry CreateEntry()
    {
        return DailyMenuEntry.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            20
        ).Value!;
    }
}
