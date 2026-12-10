using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Tests.Infrastructure;

public class EfDailyMenuRepositoryTests : IDisposable
{
    private static readonly DateOnly Day = new(2026, 11, 2);
    private static readonly Guid SoupId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid PastaId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid SaladId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    private readonly SqliteTestDatabase _database = new();

    [Fact]
    public async Task GivenPublishedMenuWithReservation_WhenReadInFreshContext_ThenStateRoundTrips()
    {
        // Arrange
        var menu = CreateMenu(Day, (SoupId, 10), (PastaId, 5));
        menu.Publish();
        var soupEntry = menu.Entries.Single(entry => entry.MenuItemId == SoupId);
        menu.ReservePortions(soupEntry.Id, 3);

        // Act
        var added = await AddAsync(menu);

        // Assert
        added.IsSuccess.Should().BeTrue();
        var stored = await ReadAsync(menu.Id);
        stored!.Id.Should().Be(menu.Id);
        stored.Date.Should().Be(Day);
        stored.OrderCutoff.Should().Be(new TimeOnly(11, 30));
        stored.IsPublished.Should().BeTrue();
        stored.Entries.Should().HaveCount(2);
        var storedSoup = stored.Entries.Single(entry => entry.Id == soupEntry.Id);
        storedSoup.MenuItemId.Should().Be(SoupId);
        storedSoup.InitialStock.Should().Be(10);
        storedSoup.AvailableStock.Should().Be(7);
        storedSoup.Version.Should().Be(1);
    }

    [Fact]
    public async Task GivenMenusAddedOutOfOrder_WhenGettingAll_ThenTheyAreOrderedByDateWithEntries()
    {
        // Arrange
        await AddAsync(CreateMenu(Day.AddDays(2), (SoupId, 1)));
        await AddAsync(CreateMenu(Day, (PastaId, 1)));
        await AddAsync(CreateMenu(Day.AddDays(1), (SaladId, 1)));

        // Act
        await using var db = _database.CreateContext();
        var all = await new EfDailyMenuRepository(db).GetAllAsync();

        // Assert
        all.Select(menu => menu.Date).Should().Equal(Day, Day.AddDays(1), Day.AddDays(2));
        all.Should().OnlyContain(menu => menu.Entries.Count == 1);
    }

    [Fact]
    public async Task GivenTrackedMenu_WhenEntriesAreChanged_ThenAddedRetainedAndRemovedEntriesAreSynchronized()
    {
        // Arrange
        var menu = CreateMenu(Day, (SoupId, 10), (PastaId, 5));
        await AddAsync(menu);
        var soupEntryId = menu.Entries.Single(entry => entry.MenuItemId == SoupId).Id;

        // Act
        await using (var db = _database.CreateContext())
        {
            var repository = new EfDailyMenuRepository(db);
            var loaded = await repository.GetByIdAsync(menu.Id);
            loaded!.UpdateMenu(Day, new TimeOnly(12, 0), [(SoupId, 20), (SaladId, 4)]).IsSuccess.Should().BeTrue();
            (await repository.UpdateAsync(loaded)).IsSuccess.Should().BeTrue();
        }

        // Assert
        var stored = await ReadAsync(menu.Id);
        stored!.OrderCutoff.Should().Be(new TimeOnly(12, 0));
        stored.Entries.Select(entry => entry.MenuItemId).Should().BeEquivalentTo([SoupId, SaladId]);
        var soup = stored.Entries.Single(entry => entry.MenuItemId == SoupId);
        soup.Id.Should().Be(soupEntryId);
        soup.InitialStock.Should().Be(20);
        soup.AvailableStock.Should().Be(20);
        soup.Version.Should().Be(1);
        (await CountEntriesAsync()).Should().Be(2);
    }

    [Fact]
    public async Task GivenDetachedMenu_WhenEntriesAreChanged_ThenAddedRetainedAndRemovedEntriesAreSynchronized()
    {
        // Arrange
        var menu = CreateMenu(Day, (SoupId, 10), (PastaId, 5));
        await AddAsync(menu);
        var soupEntryId = menu.Entries.Single(entry => entry.MenuItemId == SoupId).Id;
        menu.UpdateMenu(Day, new TimeOnly(12, 0), [(SoupId, 15), (SaladId, 4)]).IsSuccess.Should().BeTrue();

        // Act
        Result<bool> result;
        await using (var db = _database.CreateContext())
        {
            result = await new EfDailyMenuRepository(db).UpdateAsync(menu);
        }

        // Assert
        result.IsSuccess.Should().BeTrue();
        var stored = await ReadAsync(menu.Id);
        stored!.OrderCutoff.Should().Be(new TimeOnly(12, 0));
        stored.Entries.Select(entry => entry.MenuItemId).Should().BeEquivalentTo([SoupId, SaladId]);
        stored.Entries.Single(entry => entry.MenuItemId == SoupId).Id.Should().Be(soupEntryId);
        stored.Entries.Single(entry => entry.MenuItemId == SoupId).InitialStock.Should().Be(15);
        (await CountEntriesAsync()).Should().Be(2);
    }

    [Fact]
    public async Task GivenStaleEntryVersion_WhenUpdating_ThenReturnsConcurrencyConflictAndKeepsWinnerState()
    {
        // Arrange
        var menu = CreateMenu(Day, (SoupId, 10));
        menu.Publish();
        await AddAsync(menu);
        var entryId = menu.Entries.Single().Id;
        await using var firstDb = _database.CreateContext();
        await using var secondDb = _database.CreateContext();
        var first = new EfDailyMenuRepository(firstDb);
        var second = new EfDailyMenuRepository(secondDb);
        var firstMenu = await first.GetByIdAsync(menu.Id);
        var secondMenu = await second.GetByIdAsync(menu.Id);
        secondMenu!.ReservePortions(entryId, 2);
        (await second.UpdateAsync(secondMenu)).IsSuccess.Should().BeTrue();

        // Act
        firstMenu!.ReservePortions(entryId, 5);
        var result = await first.UpdateAsync(firstMenu);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("DailyMenu.ConcurrencyConflict");
        firstDb.ChangeTracker.Entries().Should().BeEmpty();
        var stored = (await ReadAsync(menu.Id))!.Entries.Single();
        stored.AvailableStock.Should().Be(8);
        stored.Version.Should().Be(1);
    }

    [Fact]
    public async Task GivenExistingMenu_WhenDeleted_ThenMenuAndItsEntriesAreRemoved()
    {
        // Arrange
        var kept = CreateMenu(Day.AddDays(1), (SoupId, 1));
        var menu = CreateMenu(Day, (SoupId, 10), (PastaId, 5));
        await AddAsync(kept);
        await AddAsync(menu);

        // Act
        Result<bool> result;
        await using (var db = _database.CreateContext())
        {
            result = await new EfDailyMenuRepository(db).DeleteAsync(menu.Id);
        }

        // Assert
        result.IsSuccess.Should().BeTrue();
        (await ReadAsync(menu.Id)).Should().BeNull();
        (await ReadAsync(kept.Id))!.Entries.Should().ContainSingle();
        (await CountEntriesAsync()).Should().Be(1);
    }

    [Fact]
    public async Task GivenExistingMenu_WhenAddingSameIdAgain_ThenReturnsDuplicateConflict()
    {
        // Arrange
        var menu = CreateMenu(Day, (SoupId, 10));
        await AddAsync(menu);

        // Act
        var result = await AddAsync(menu);

        // Assert
        result.Error.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("DailyMenu.DuplicateId");
        (await CountEntriesAsync()).Should().Be(1);
    }

    [Fact]
    public async Task GivenDifferentMenuWithExistingDate_WhenAdding_ThenReturnsDateConflict()
    {
        await AddAsync(CreateMenu(Day, (SoupId, 10)));

        var result = await AddAsync(CreateMenu(Day, (PastaId, 5)));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenu.DateAlreadyExists");
        result.Error.Type.Should().Be(ErrorType.Conflict);
        await using var db = _database.CreateContext();
        (await db.DailyMenus.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task GivenAnotherMenuOnTargetDate_WhenUpdating_ThenReturnsDateConflict()
    {
        var existing = CreateMenu(Day, (SoupId, 10));
        var changing = CreateMenu(Day.AddDays(1), (PastaId, 5));
        await AddAsync(existing);
        await AddAsync(changing);
        changing.UpdateMenu(Day, changing.OrderCutoff, [(PastaId, 5)]);

        await using var db = _database.CreateContext();
        var result = await new EfDailyMenuRepository(db).UpdateAsync(changing);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenu.DateAlreadyExists");
        result.Error.Type.Should().Be(ErrorType.Conflict);
        (await db.DailyMenus.CountAsync()).Should().Be(2);
    }

    [Fact]
    public async Task GivenMissingOrNullMenu_WhenWriting_ThenReturnsExistingErrors()
    {
        // Arrange
        var missing = CreateMenu(Day, (SoupId, 1));
        await using var db = _database.CreateContext();
        var repository = new EfDailyMenuRepository(db);

        // Act
        var updated = await repository.UpdateAsync(missing);
        var deleted = await repository.DeleteAsync(missing.Id);
        var addedNull = await repository.AddAsync(null!);
        var updatedNull = await repository.UpdateAsync(null!);

        // Assert
        updated.Error.Code.Should().Be("DailyMenu.NotFound");
        deleted.Error.Code.Should().Be("DailyMenu.NotFound");
        deleted.Error.Type.Should().Be(ErrorType.NotFound);
        addedNull.Error.Code.Should().Be("DailyMenu.Required");
        updatedNull.Error.Type.Should().Be(ErrorType.Validation);
        (await CountEntriesAsync()).Should().Be(0);
    }

    [Fact]
    public async Task GivenReturnedMenuMutatedWithoutWrite_WhenReadAgain_ThenStoredStateIsUnchanged()
    {
        // Arrange
        var menu = CreateMenu(Day, (SoupId, 10), (PastaId, 5));
        await AddAsync(menu);
        await using var db = _database.CreateContext();
        var repository = new EfDailyMenuRepository(db);
        var loaded = await repository.GetByIdAsync(menu.Id);

        // Act
        loaded!.UpdateMenu(Day, new TimeOnly(9, 0), [(SaladId, 1)]);
        var reloaded = await repository.GetByIdAsync(menu.Id);
        var all = await repository.GetAllAsync();

        // Assert
        reloaded!.Entries.Should().HaveCount(2);
        reloaded.OrderCutoff.Should().Be(new TimeOnly(11, 30));
        all.Single().Entries.Should().HaveCount(2);
        (await ReadAsync(menu.Id))!.Entries.Should().HaveCount(2);
    }

    public void Dispose() => _database.Dispose();

    private static DailyMenu CreateMenu(DateOnly date, params (Guid MenuItemId, int Stock)[] entries)
    {
        var menu = DailyMenu.Create(date, new TimeOnly(11, 30)).Value;
        foreach (var (menuItemId, stock) in entries)
            menu.AddEntry(DailyMenuEntry.Create(menuItemId, stock).Value);
        return menu;
    }

    private async Task<Result<bool>> AddAsync(DailyMenu menu)
    {
        await using var db = _database.CreateContext();
        return await new EfDailyMenuRepository(db).AddAsync(menu);
    }

    private async Task<DailyMenu?> ReadAsync(Guid id)
    {
        await using var db = _database.CreateContext();
        return await new EfDailyMenuRepository(db).GetByIdAsync(id);
    }

    private async Task<int> CountEntriesAsync()
    {
        await using var db = _database.CreateContext();
        return await db.Set<DailyMenuEntry>().CountAsync();
    }
}
