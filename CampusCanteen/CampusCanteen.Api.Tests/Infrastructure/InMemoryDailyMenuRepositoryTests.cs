using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Infrastructure;

namespace CampusCanteen.Api.Tests.Infrastructure;

public class InMemoryDailyMenuRepositoryTests
{
    [Fact]
    public void GivenExistingMenu_WhenAnotherMenuWithSameIdIsAdded_ThenRejectsDuplicateAndPreservesOriginal()
    {
        var repository = new InMemoryDailyMenuRepository();
        var menu = CreateMenu();
        Assert.True(repository.Add(menu));
        Assert.False(repository.Add(new DailyMenu(menu.Id, menu.Date.AddDays(1), menu.OrderCutoff)));
        Assert.Same(menu, repository.GetById(menu.Id));
    }

    [Fact]
    public void GivenExistingAndMissingMenus_WhenUpdated_ThenReplacesExistingButDoesNotInsertMissing()
    {
        var repository = new InMemoryDailyMenuRepository();
        var menu = CreateMenu();
        Assert.False(repository.Update(menu));
        Assert.Null(repository.GetById(menu.Id));
        repository.Add(menu);
        var replacement = new DailyMenu(menu.Id, menu.Date.AddDays(1), menu.OrderCutoff);

        Assert.True(repository.Update(replacement));
        Assert.Same(replacement, repository.GetById(menu.Id));
    }

    [Fact]
    public void GivenExistingMenu_WhenDeletedRepeatedly_ThenRemovesItAndReturnsFalseForRepeat()
    {
        var repository = new InMemoryDailyMenuRepository();
        var menu = CreateMenu();
        repository.Add(menu);

        Assert.True(repository.Delete(menu.Id));
        Assert.Null(repository.GetById(menu.Id));
        Assert.False(repository.Delete(menu.Id));
    }

    [Fact]
    public void GivenRepositoryContents_WhenAllMenusAreRetrieved_ThenReturnsMembershipSnapshot()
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
    public void GivenConcurrentDeleteRequests_WhenMenuIsDeleted_ThenOnlyOneSucceeds()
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

    private static DailyMenu CreateMenu(int id = 1) =>
        new(Guid.Parse($"a17c4e92-6b35-4d81-9f20-7a3c5e8b{id:x4}"),
            new DateOnly(2026, 10, 21), new TimeOnly(10, 0));
}
