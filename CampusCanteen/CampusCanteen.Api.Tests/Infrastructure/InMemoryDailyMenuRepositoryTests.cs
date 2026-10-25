using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Infrastructure;

namespace CampusCanteen.Api.Tests.Infrastructure;

public class InMemoryDailyMenuRepositoryTests
{
    [Fact]
    public async Task Add_WithSameMenuTwice_ReturnsConflictAndPreservesOriginal()
    {
        var repository = new InMemoryDailyMenuRepository();
        var menu = CreateMenu();

        Assert.True((await repository.AddAsync(menu)).IsSuccess);
        var duplicate = await repository.AddAsync(menu);

        Assert.True(duplicate.IsFailure);
        Assert.Equal("DailyMenu.DuplicateId", duplicate.Error.Code);
        Assert.Same(menu, Assert.Single(await repository.GetAllAsync()));
    }

    [Fact]
    public async Task Add_StoresMenusWithGeneratedIds()
    {
        var repository = new InMemoryDailyMenuRepository();
        var menu = CreateMenu();
        Assert.True((await repository.AddAsync(menu)).IsSuccess);
        var other = DailyMenu.Create(menu.Date.AddDays(1), menu.OrderCutoff).Value;
        Assert.NotEqual(menu.Id, other.Id);
        Assert.True((await repository.AddAsync(other)).IsSuccess);
        Assert.Same(menu, await repository.GetByIdAsync(menu.Id));
    }

    [Fact]
    public async Task Update_ReplacesExistingMenuButDoesNotInsertMissingMenu()
    {
        var repository = new InMemoryDailyMenuRepository();
        var menu = CreateMenu();
        Assert.False((await repository.UpdateAsync(menu)).IsSuccess);
        Assert.Null(await repository.GetByIdAsync(menu.Id));
        await repository.AddAsync(menu);
        menu.UpdateMenu(menu.Date.AddDays(1), menu.OrderCutoff,
            menu.Entries.Select(entry => (entry.MenuItemId, entry.InitialStock)).ToArray());

        Assert.True((await repository.UpdateAsync(menu)).IsSuccess);
        Assert.Same(menu, await repository.GetByIdAsync(menu.Id));
        Assert.Equal(menu.Date, (await repository.GetByIdAsync(menu.Id))!.Date);
    }

    [Fact]
    public async Task Delete_RemovesExistingMenuAndReturnsFalseWhenRepeated()
    {
        var repository = new InMemoryDailyMenuRepository();
        var menu = CreateMenu();
        await repository.AddAsync(menu);

        Assert.True((await repository.DeleteAsync(menu.Id)).IsSuccess);
        Assert.Null(await repository.GetByIdAsync(menu.Id));
        Assert.False((await repository.DeleteAsync(menu.Id)).IsSuccess);
    }

    [Fact]
    public async Task GetAll_ReturnsMembershipSnapshot()
    {
        var repository = new InMemoryDailyMenuRepository();
        var menu = CreateMenu();
        await repository.AddAsync(menu);
        var snapshot = await repository.GetAllAsync();
        await repository.DeleteAsync(menu.Id);
        await repository.AddAsync(CreateMenu(2));

        Assert.Single(snapshot);
        Assert.Same(menu, snapshot[0]);
        Assert.NotEqual(menu.Id, (await repository.GetAllAsync())[0].Id);
    }

    [Fact]
    public async Task Delete_ConcurrentRequests_OnlyOneSucceeds()
    {
        var repository = new InMemoryDailyMenuRepository();
        var menu = CreateMenu();
        await repository.AddAsync(menu);
        var results = await Task.WhenAll(Enumerable.Range(0, 100)
            .Select(_ => Task.Run(() => repository.DeleteAsync(menu.Id))));

        Assert.Single(results, result => result.IsSuccess);
        Assert.Null(await repository.GetByIdAsync(menu.Id));
    }

    private static DailyMenu CreateMenu(int offset = 0) =>
        DailyMenu.Create(new DateOnly(2026, 10, 21).AddDays(offset), new TimeOnly(10, 0)).Value;
}
