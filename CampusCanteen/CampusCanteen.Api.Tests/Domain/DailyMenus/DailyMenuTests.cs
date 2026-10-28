using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.DailyMenus;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Domain.DailyMenus;

public class DailyMenuTests
{
    private static readonly DateOnly MenuDate = new(2026, 10, 20);
    private static readonly TimeOnly Cutoff = new(10, 0);
    private static readonly Guid FirstItemId = Guid.Parse("e4a63b19-82d7-4c05-bf31-6d9a2e7c3f03");
    private static readonly Guid SecondItemId = Guid.Parse("5f8d2c71-a943-46e0-b135-9c7a4d6e8f04");
    private static readonly Guid UnknownEntryId = Guid.Parse("7d3a9c51-4e26-48b0-a572-1f8c6d2e9b99");

    [Fact]
    public void Given_ValidData_When_CreatingMenu_Then_CreatesUnpublishedEmptyMenu()
    {
        var result = DailyMenu.Create(MenuDate, Cutoff);

        result.IsSuccess.Should().BeTrue();
        result.Value.Id.Should().NotBe(Guid.Empty);
        result.Value.Date.Should().Be(MenuDate);
        result.Value.OrderCutoff.Should().Be(Cutoff);
        result.Value.IsPublished.Should().BeFalse();
        result.Value.Entries.Should().BeEmpty();
    }

    [Fact]
    public void Given_DefaultDate_When_CreatingMenu_Then_ReturnsValidationError()
    {
        var result = DailyMenu.Create(default, Cutoff);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenu.InvalidDate");
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public void Given_NewEntry_When_AddingEntry_Then_AddsEntryToMenu()
    {
        var menu = CreateMenu();
        var entry = CreateEntry(FirstItemId);

        var result = menu.AddEntry(entry);

        result.IsSuccess.Should().BeTrue();
        menu.Entries.Should().ContainSingle().Which.Should().BeSameAs(entry);
    }

    [Fact]
    public void Given_NullEntry_When_AddingEntry_Then_ReturnsValidationError()
    {
        var menu = CreateMenu();

        var result = menu.AddEntry(null!);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenu.NullEntry");
        result.Error.Type.Should().Be(ErrorType.Validation);
        menu.Entries.Should().BeEmpty();
    }

    [Fact]
    public void Given_EntryForSameMenuItem_When_AddingEntry_Then_ReturnsConflictAndKeepsEntries()
    {
        var menu = CreateMenu();
        var existing = CreateEntry(FirstItemId, 20);
        menu.AddEntry(existing);

        var result = menu.AddEntry(CreateEntry(FirstItemId, 10));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenu.DuplicateItem");
        result.Error.Type.Should().Be(ErrorType.Conflict);
        menu.Entries.Should().ContainSingle().Which.Should().BeSameAs(existing);
    }

    [Fact]
    public void Given_MenuWithEntries_When_Publishing_Then_PublishesMenu()
    {
        var menu = CreateMenuWithEntry();

        var result = menu.Publish();

        result.IsSuccess.Should().BeTrue();
        menu.IsPublished.Should().BeTrue();
    }

    [Fact]
    public void Given_MenuWithoutEntries_When_Publishing_Then_ReturnsConflictAndStaysUnpublished()
    {
        var menu = CreateMenu();

        var result = menu.Publish();

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenu.NoEntries");
        result.Error.Type.Should().Be(ErrorType.Conflict);
        menu.IsPublished.Should().BeFalse();
    }

    [Fact]
    public void Given_PublishedMenu_When_Publishing_Then_ReturnsConflictAndStaysPublished()
    {
        var menu = CreatePublishedMenu();

        var result = menu.Publish();

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenu.AlreadyPublished");
        result.Error.Type.Should().Be(ErrorType.Conflict);
        menu.IsPublished.Should().BeTrue();
    }

    [Fact]
    public void Given_PublishedMenu_When_ReservingPortions_Then_DecreasesEntryStock()
    {
        var menu = CreatePublishedMenu();
        var entry = menu.Entries[0];

        var result = menu.ReservePortions(entry.Id, 5);

        result.IsSuccess.Should().BeTrue();
        entry.AvailableStock.Should().Be(15);
        entry.Version.Should().Be(1);
    }

    [Fact]
    public void Given_UnpublishedMenu_When_ReservingPortions_Then_ReturnsConflictAndKeepsStock()
    {
        var menu = CreateMenuWithEntry();
        var entry = menu.Entries[0];

        var result = menu.ReservePortions(entry.Id, 5);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenu.Unpublished");
        result.Error.Type.Should().Be(ErrorType.Conflict);
        entry.AvailableStock.Should().Be(20);
    }

    [Fact]
    public void Given_UnknownEntry_When_ReservingPortions_Then_ReturnsNotFound()
    {
        var menu = CreatePublishedMenu();

        var result = menu.ReservePortions(UnknownEntryId, 5);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenu.EntryNotFound");
        result.Error.Type.Should().Be(ErrorType.NotFound);
        menu.Entries[0].AvailableStock.Should().Be(20);
    }

    [Fact]
    public void Given_InsufficientStock_When_ReservingPortions_Then_ReturnsEntryConflict()
    {
        var menu = CreatePublishedMenu();
        var entry = menu.Entries[0];

        var result = menu.ReservePortions(entry.Id, 21);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenuEntry.InsufficientStock");
        entry.AvailableStock.Should().Be(20);
    }

    [Fact]
    public void Given_ReservedPortions_When_ReleasingPortions_Then_RestoresEntryStock()
    {
        var menu = CreatePublishedMenu();
        var entry = menu.Entries[0];
        menu.ReservePortions(entry.Id, 5);

        var result = menu.ReleasePortions(entry.Id, 3);

        result.IsSuccess.Should().BeTrue();
        entry.AvailableStock.Should().Be(18);
        entry.Version.Should().Be(2);
    }

    [Fact]
    public void Given_UnknownEntry_When_ReleasingPortions_Then_ReturnsNotFound()
    {
        var menu = CreateMenu();

        var result = menu.ReleasePortions(UnknownEntryId, 3);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenu.EntryNotFound");
        result.Error.Type.Should().Be(ErrorType.NotFound);
    }

    [Theory]
    [InlineData("2026-10-20T09:30:00+03:00", true)]
    [InlineData("2026-10-20T09:59:59+03:00", true)]
    [InlineData("2026-10-20T10:00:00+03:00", false)]
    [InlineData("2026-10-21T09:00:00+03:00", false)]
    public void Given_PublishedMenu_When_CheckingOrderAcceptance_Then_AcceptsOnlyBeforeCutoffOnMenuDate(
        string now, bool expected)
    {
        var menu = CreatePublishedMenu();

        var accepts = menu.AcceptsOrders(DateTimeOffset.Parse(now));

        accepts.Should().Be(expected);
    }

    [Fact]
    public void Given_UnpublishedMenu_When_CheckingOrderAcceptance_Then_ReturnsFalse()
    {
        var menu = CreateMenuWithEntry();

        var accepts = menu.AcceptsOrders(DateTimeOffset.Parse("2026-10-20T09:30:00+03:00"));

        accepts.Should().BeFalse();
    }

    [Fact]
    public void Given_DraftMenu_When_UpdatingDateCutoffAndEntries_Then_ReplacesAllValues()
    {
        var menu = CreateMenu();
        var newDate = new DateOnly(2026, 10, 21);
        var newCutoff = new TimeOnly(11, 30);

        var result = menu.UpdateMenu(newDate, newCutoff, [(FirstItemId, 15)]);

        result.IsSuccess.Should().BeTrue();
        menu.Date.Should().Be(newDate);
        menu.OrderCutoff.Should().Be(newCutoff);
        var entry = menu.Entries.Should().ContainSingle().Subject;
        entry.MenuItemId.Should().Be(FirstItemId);
        entry.InitialStock.Should().Be(15);
        entry.AvailableStock.Should().Be(15);
    }

    [Fact]
    public void Given_EntriesWithoutReservations_When_UpdatingWithSubset_Then_RemovesOmittedEntries()
    {
        var menu = CreateMenu();
        menu.UpdateMenu(MenuDate, Cutoff, [(FirstItemId, 10), (SecondItemId, 20)]);

        var result = menu.UpdateMenu(MenuDate, Cutoff, [(SecondItemId, 25)]);

        result.IsSuccess.Should().BeTrue();
        var entry = menu.Entries.Should().ContainSingle().Subject;
        entry.MenuItemId.Should().Be(SecondItemId);
        entry.InitialStock.Should().Be(25);
    }

    [Fact]
    public void Given_DraftMenuWithEntries_When_UpdatingWithNoEntries_Then_ClearsEntries()
    {
        var menu = CreateMenuWithEntry();

        var result = menu.UpdateMenu(MenuDate, Cutoff, []);

        result.IsSuccess.Should().BeTrue();
        menu.Entries.Should().BeEmpty();
    }

    [Fact]
    public void Given_ExistingEntry_When_UpdatingWithSameStock_Then_KeepsEntryAndVersion()
    {
        var menu = CreateMenuWithEntry();
        var entry = menu.Entries[0];

        var result = menu.UpdateMenu(MenuDate, Cutoff, [(FirstItemId, 20)]);

        result.IsSuccess.Should().BeTrue();
        menu.Entries.Should().ContainSingle().Which.Should().BeSameAs(entry);
        entry.Version.Should().Be(0);
    }

    [Fact]
    public void Given_ReservedPortions_When_IncreasingStock_Then_PreservesReservedPortions()
    {
        var menu = CreatePublishedMenuWithReservation(reserved: 5);

        var result = menu.UpdateMenu(MenuDate, Cutoff, [(FirstItemId, 30)]);

        result.IsSuccess.Should().BeTrue();
        var entry = menu.Entries.Should().ContainSingle().Subject;
        entry.InitialStock.Should().Be(30);
        entry.AvailableStock.Should().Be(25);
        entry.ReservedCount.Should().Be(5);
        entry.Version.Should().Be(2);
    }

    [Fact]
    public void Given_ReservedPortions_When_SettingStockEqualToReserved_Then_LeavesNoAvailableStock()
    {
        var menu = CreatePublishedMenuWithReservation(reserved: 5);

        var result = menu.UpdateMenu(MenuDate, Cutoff, [(FirstItemId, 5)]);

        result.IsSuccess.Should().BeTrue();
        var entry = menu.Entries.Should().ContainSingle().Subject;
        entry.InitialStock.Should().Be(5);
        entry.AvailableStock.Should().Be(0);
    }

    [Fact]
    public void Given_PublishedMenu_When_UpdatingCutoffOnSameDate_Then_UpdatesCutoff()
    {
        var menu = CreatePublishedMenu();

        var result = menu.UpdateMenu(MenuDate, new TimeOnly(11, 0), [(FirstItemId, 20)]);

        result.IsSuccess.Should().BeTrue();
        menu.OrderCutoff.Should().Be(new TimeOnly(11, 0));
        menu.IsPublished.Should().BeTrue();
    }

    [Fact]
    public void Given_NullEntries_When_UpdatingMenu_Then_ReturnsValidationErrorAndKeepsMenu()
    {
        var menu = CreateMenuWithEntry();

        var result = menu.UpdateMenu(new DateOnly(2026, 10, 21), new TimeOnly(11, 0), null!);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenu.NullEntries");
        result.Error.Type.Should().Be(ErrorType.Validation);
        AssertUnchanged(menu);
    }

    [Fact]
    public void Given_DefaultDate_When_UpdatingMenu_Then_ReturnsValidationErrorAndKeepsMenu()
    {
        var menu = CreateMenuWithEntry();

        var result = menu.UpdateMenu(default, new TimeOnly(11, 0), []);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenu.InvalidDate");
        result.Error.Type.Should().Be(ErrorType.Validation);
        AssertUnchanged(menu);
    }

    [Fact]
    public void Given_PublishedMenu_When_ChangingDate_Then_ReturnsConflictAndKeepsMenu()
    {
        var menu = CreatePublishedMenu();

        var result = menu.UpdateMenu(new DateOnly(2026, 10, 21), new TimeOnly(11, 0), [(FirstItemId, 20)]);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenu.PublishedDateChange");
        result.Error.Type.Should().Be(ErrorType.Conflict);
        AssertUnchanged(menu);
    }

    [Fact]
    public void Given_EmptyMenuItemId_When_UpdatingMenu_Then_ReturnsValidationErrorAndKeepsMenu()
    {
        var menu = CreateMenuWithEntry();

        var result = menu.UpdateMenu(new DateOnly(2026, 10, 21), new TimeOnly(11, 0), [(Guid.Empty, 10)]);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenu.EmptyMenuItemId");
        result.Error.Type.Should().Be(ErrorType.Validation);
        AssertUnchanged(menu);
    }

    [Fact]
    public void Given_NegativeStock_When_UpdatingMenu_Then_ReturnsValidationErrorAndKeepsMenu()
    {
        var menu = CreateMenuWithEntry();

        var result = menu.UpdateMenu(new DateOnly(2026, 10, 21), new TimeOnly(11, 0), [(FirstItemId, -1)]);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenu.NegativeStock");
        result.Error.Type.Should().Be(ErrorType.Validation);
        AssertUnchanged(menu);
    }

    [Fact]
    public void Given_DuplicateMenuItems_When_UpdatingMenu_Then_ReturnsConflictAndKeepsMenu()
    {
        var menu = CreateMenuWithEntry();

        var result = menu.UpdateMenu(
            new DateOnly(2026, 10, 21), new TimeOnly(11, 0), [(SecondItemId, 10), (SecondItemId, 20)]);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenu.DuplicateItem");
        result.Error.Type.Should().Be(ErrorType.Conflict);
        AssertUnchanged(menu);
    }

    [Fact]
    public void Given_PublishedMenu_When_UpdatingWithNoEntries_Then_ReturnsConflictAndKeepsMenu()
    {
        var menu = CreatePublishedMenu();

        var result = menu.UpdateMenu(MenuDate, new TimeOnly(11, 0), []);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenu.NoEntries");
        result.Error.Type.Should().Be(ErrorType.Conflict);
        AssertUnchanged(menu);
    }

    [Fact]
    public void Given_EntryWithReservedPortions_When_RemovingEntry_Then_ReturnsConflictAndKeepsMenu()
    {
        var menu = CreatePublishedMenuWithReservation(reserved: 5);
        var entry = menu.Entries[0];

        var result = menu.UpdateMenu(MenuDate, new TimeOnly(11, 0), [(SecondItemId, 10)]);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenu.ReservedEntryRemoval");
        result.Error.Type.Should().Be(ErrorType.Conflict);
        menu.OrderCutoff.Should().Be(Cutoff);
        menu.Entries.Should().ContainSingle().Which.Should().BeSameAs(entry);
        entry.AvailableStock.Should().Be(15);
    }

    [Fact]
    public void Given_ReservedPortions_When_SettingStockBelowReserved_Then_ReturnsConflictAndKeepsMenu()
    {
        var menu = CreatePublishedMenuWithReservation(reserved: 5);
        var entry = menu.Entries[0];

        var result = menu.UpdateMenu(MenuDate, new TimeOnly(11, 0), [(FirstItemId, 4), (SecondItemId, 10)]);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenu.StockBelowReserved");
        result.Error.Type.Should().Be(ErrorType.Conflict);
        menu.OrderCutoff.Should().Be(Cutoff);
        menu.Entries.Should().ContainSingle().Which.Should().BeSameAs(entry);
        entry.InitialStock.Should().Be(20);
        entry.AvailableStock.Should().Be(15);
        entry.Version.Should().Be(1);
    }

    private static void AssertUnchanged(DailyMenu menu)
    {
        menu.Date.Should().Be(MenuDate);
        menu.OrderCutoff.Should().Be(Cutoff);
        var entry = menu.Entries.Should().ContainSingle().Subject;
        entry.MenuItemId.Should().Be(FirstItemId);
        entry.InitialStock.Should().Be(20);
        entry.Version.Should().Be(0);
    }

    private static DailyMenu CreateMenu() => DailyMenu.Create(MenuDate, Cutoff).Value;

    private static DailyMenuEntry CreateEntry(Guid menuItemId, int stock = 20) =>
        DailyMenuEntry.Create(menuItemId, stock).Value;

    private static DailyMenu CreateMenuWithEntry()
    {
        var menu = CreateMenu();
        menu.AddEntry(CreateEntry(FirstItemId));
        return menu;
    }

    private static DailyMenu CreatePublishedMenu()
    {
        var menu = CreateMenuWithEntry();
        menu.Publish();
        return menu;
    }

    private static DailyMenu CreatePublishedMenuWithReservation(int reserved)
    {
        var menu = CreatePublishedMenu();
        menu.ReservePortions(menu.Entries[0].Id, reserved);
        return menu;
    }
}
