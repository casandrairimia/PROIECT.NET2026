using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Infrastructure;

namespace CampusCanteen.Api.Tests.Infrastructure;

public class InMemoryDailyMenuRepositoryTests
{
    [Fact]
    public void GivenNewMenus_WhenAddingToRepository_ThenStoresMenusWithGeneratedIds()
    {
        var repository = new InMemoryDailyMenuRepository();
        var menu = CreateMenu();
        Assert.True(repository.Add(menu));
        var other = new DailyMenu(menu.Date.AddDays(1), menu.OrderCutoff);
        Assert.NotEqual(menu.Id, other.Id);
        Assert.True(repository.Add(other));
        Assert.Same(menu, repository.GetById(menu.Id));
    }

    [Fact]
    public void GivenExistingAndMissingMenus_WhenUpdatingRepository_ThenReplacesOnlyExistingMenu()
    {
        var repository = new InMemoryDailyMenuRepository();
        var menu = CreateMenu();
        Assert.False(repository.Update(menu));
        Assert.Null(repository.GetById(menu.Id));
        repository.Add(menu);
        menu.UpdateMenu(menu.Date.AddDays(1), menu.OrderCutoff,
            menu.Entries.Select(entry => (entry.MenuItemId, entry.InitialStock)).ToArray());

        Assert.True(repository.Update(menu));
        Assert.Same(menu, repository.GetById(menu.Id));
        Assert.Equal(menu.Date, repository.GetById(menu.Id)!.Date);
    }

    [Fact]
    public void GivenExistingMenu_WhenDeletingFromRepository_ThenRemovesItAndReturnsFalseWhenRepeated()
    {
        var repository = new InMemoryDailyMenuRepository();
        var menu = CreateMenu();
        repository.Add(menu);

        Assert.True(repository.Delete(menu.Id));
        Assert.Null(repository.GetById(menu.Id));
        Assert.False(repository.Delete(menu.Id));
    }

    [Fact]
    public void GivenRepositoryContents_WhenGettingAllMenus_ThenReturnsMembershipSnapshot()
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
    public void GivenConcurrentDeleteRequests_WhenDeletingMenu_ThenOnlyOneSucceeds()
    {
        var repository = new InMemoryDailyMenuRepository();
        var menu = CreateMenu();
        repository.Add(menu);
        var successes = 0;
        Parallel.For(0, 100, _ =>
        {
            if (repository.Delete(menu.Id))
                Interlocked.Increment(ref successes);
        });

        Assert.Equal(1, successes);
        Assert.Null(repository.GetById(menu.Id));
    }

    private static DailyMenu CreateMenu(int offset = 0) =>
        new(new DateOnly(2026, 10, 21).AddDays(offset), new TimeOnly(10, 0));
}
