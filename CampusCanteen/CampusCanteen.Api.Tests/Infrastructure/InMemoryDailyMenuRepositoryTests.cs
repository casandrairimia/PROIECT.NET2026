using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Infrastructure;

namespace CampusCanteen.Api.Tests.Infrastructure;

public class InMemoryDailyMenuRepositoryTests
{
    [Fact]
    public void Add_WithSameMenuTwice_ReturnsConflictAndPreservesOriginal()
    {
        var repository = new InMemoryDailyMenuRepository();
        var menu = CreateMenu();

        Assert.True(repository.Add(menu).IsSuccess);
        var duplicate = repository.Add(menu);

        Assert.True(duplicate.IsFailure);
        Assert.Equal("DailyMenu.DuplicateId", duplicate.Error.Code);
        Assert.Same(menu, Assert.Single(repository.GetAll()));
    }

    [Fact]
    public void Add_StoresMenusWithGeneratedIds()
    {
        var repository = new InMemoryDailyMenuRepository();
        var menu = CreateMenu();
        Assert.True(repository.Add(menu).IsSuccess);
        var other = DailyMenu.Create(menu.Date.AddDays(1), menu.OrderCutoff).Value;
        Assert.NotEqual(menu.Id, other.Id);
        Assert.True(repository.Add(other).IsSuccess);
        Assert.Same(menu, repository.GetById(menu.Id));
    }

    [Fact]
    public void Update_ReplacesExistingMenuButDoesNotInsertMissingMenu()
    {
        var repository = new InMemoryDailyMenuRepository();
        var menu = CreateMenu();
        Assert.False(repository.Update(menu).IsSuccess);
        Assert.Null(repository.GetById(menu.Id));
        repository.Add(menu);
        menu.UpdateMenu(menu.Date.AddDays(1), menu.OrderCutoff,
            menu.Entries.Select(entry => (entry.MenuItemId, entry.InitialStock)).ToArray());

        Assert.True(repository.Update(menu).IsSuccess);
        Assert.Same(menu, repository.GetById(menu.Id));
        Assert.Equal(menu.Date, repository.GetById(menu.Id)!.Date);
    }

    [Fact]
    public void Delete_RemovesExistingMenuAndReturnsFalseWhenRepeated()
    {
        var repository = new InMemoryDailyMenuRepository();
        var menu = CreateMenu();
        repository.Add(menu);

        Assert.True(repository.Delete(menu.Id).IsSuccess);
        Assert.Null(repository.GetById(menu.Id));
        Assert.False(repository.Delete(menu.Id).IsSuccess);
    }

    [Fact]
    public void GetAll_ReturnsMembershipSnapshot()
    {
        var repository = new InMemoryDailyMenuRepository();
        var menu = CreateMenu();
        repository.Add(menu);
        var snapshot = repository.GetAll();
        repository.Delete(menu.Id);
        repository.Add(CreateMenu(2));

        Assert.Single(snapshot);
        Assert.Same(menu, snapshot[0]);
        Assert.NotEqual(menu.Id, repository.GetAll()[0].Id);
    }

    [Fact]
    public void Delete_ConcurrentRequests_OnlyOneSucceeds()
    {
        var repository = new InMemoryDailyMenuRepository();
        var menu = CreateMenu();
        repository.Add(menu);
        var successes = 0;
        Parallel.For(0, 100, _ =>
        {
            if (repository.Delete(menu.Id).IsSuccess)
                Interlocked.Increment(ref successes);
        });

        Assert.Equal(1, successes);
        Assert.Null(repository.GetById(menu.Id));
    }

    private static DailyMenu CreateMenu(int offset = 0) =>
        DailyMenu.Create(new DateOnly(2026, 10, 21).AddDays(offset), new TimeOnly(10, 0)).Value;
}
