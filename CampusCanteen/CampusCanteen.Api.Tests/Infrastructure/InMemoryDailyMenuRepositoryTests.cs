using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Infrastructure;

namespace CampusCanteen.Api.Tests.Infrastructure;

public class InMemoryDailyMenuRepositoryTests
{
    [Fact]
    public void Add_RejectsDuplicateIdWithoutReplacingOriginal()
    {
        var repository = new InMemoryDailyMenuRepository();
        var menu = CreateMenu();
        Assert.True(repository.Add(menu).IsSuccess);
        Assert.False(repository.Add(DailyMenu.Create(menu.Id, menu.Date.AddDays(1), menu.OrderCutoff).Value!).IsSuccess);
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
        var replacement = DailyMenu.Create(menu.Id, menu.Date.AddDays(1), menu.OrderCutoff).Value!;

        Assert.True(repository.Update(replacement).IsSuccess);
        Assert.Same(replacement, repository.GetById(menu.Id));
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
        repository.Add(CreateMenu());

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

    private static DailyMenu CreateMenu() =>
        DailyMenu.Create(Guid.NewGuid(), new DateOnly(2026, 10, 21), new TimeOnly(10, 0)).Value!;
}
