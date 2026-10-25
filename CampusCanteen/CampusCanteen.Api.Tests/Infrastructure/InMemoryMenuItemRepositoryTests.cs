using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Infrastructure;
using Xunit;

namespace CampusCanteen.Api.Tests.Infrastructure;

public class InMemoryMenuItemRepositoryTests
{
    // ---------- CRUD ----------

    [Fact]
    public void Add_ThenGetById_ShouldReturnItem()
    {
        var repo = new InMemoryMenuItemRepository();
        var item = CreateItem();

        Assert.True(repo.Add(item).IsSuccess);
        Assert.Same(item, repo.GetById(item.Id));
    }

    [Fact]
    public void Update_ExistingItem_ShouldReturnTrue_AndKeepNewState()
    {
        var repo = new InMemoryMenuItemRepository();
        var item = CreateItem();
        repo.Add(item);

        item.UpdateDetails("Ciorbă de burtă", "Nouă", 15m);

        Assert.True(repo.Update(item).IsSuccess);
        Assert.Equal("Ciorbă de burtă", repo.GetById(item.Id)!.Name);
    }

    [Fact]
    public void Delete_ExistingItem_ShouldReturnTrue_AndRemoveIt()
    {
        var repo = new InMemoryMenuItemRepository();
        var item = CreateItem();
        repo.Add(item);

        Assert.True(repo.Delete(item.Id).IsSuccess);
        Assert.Null(repo.GetById(item.Id));
    }

    [Fact]
    public void GetAll_ShouldReturnAllItems()
    {
        var repo = new InMemoryMenuItemRepository();
        repo.Add(CreateItem("A"));
        repo.Add(CreateItem("B"));

        Assert.Equal(2, repo.GetAll().Count);
    }

    [Fact]
    public void Create_GeneratesDistinctIds()
    {
        Assert.NotEqual(CreateItem().Id, CreateItem().Id);
    }

    [Fact]
    public void Add_WithSameItemTwice_ReturnsConflictAndPreservesOriginal()
    {
        var repo = new InMemoryMenuItemRepository();
        var item = CreateItem();

        Assert.True(repo.Add(item).IsSuccess);
        var duplicate = repo.Add(item);

        Assert.True(duplicate.IsFailure);
        Assert.Equal("MenuItem.DuplicateId", duplicate.Error.Code);
        Assert.Same(item, Assert.Single(repo.GetAll()));
    }

    [Fact]
    public void ConcurrentAdds_WithSameItem_ExactlyOneShouldWin()
    {
        var repo = new InMemoryMenuItemRepository();
        var item = CreateItem();
        var wins = 0;

        Parallel.For(0, 200, _ =>
        {
            if (repo.Add(item).IsSuccess)
                Interlocked.Increment(ref wins);
        });

        Assert.Equal(1, wins);
        Assert.Same(item, Assert.Single(repo.GetAll()));
    }

    // ---------- resurse inexistente ----------

    [Fact]
    public void GetById_WhenMissing_ShouldReturnNull()
    {
        var repo = new InMemoryMenuItemRepository();

        Assert.Null(repo.GetById(new Guid("7d3a9c51-4e26-48b0-a572-1f8c6d2e9b99")));
    }

    [Fact]
    public void Update_WhenMissing_ShouldReturnFalse_WithoutException()
    {
        var repo = new InMemoryMenuItemRepository();

        Assert.False(repo.Update(CreateItem()).IsSuccess);
    }

    [Fact]
    public void Delete_WhenMissing_ShouldReturnFalse_WithoutException()
    {
        var repo = new InMemoryMenuItemRepository();

        Assert.False(repo.Delete(new Guid("7d3a9c51-4e26-48b0-a572-1f8c6d2e9b99")).IsSuccess);
    }

    // ---------- snapshot ----------

    [Fact]
    public void GetAll_ShouldReturnSnapshot_NotAffectedByLaterChanges()
    {
        var repo = new InMemoryMenuItemRepository();
        var first = CreateItem("A");
        repo.Add(first);

        var snapshot = repo.GetAll();

        repo.Add(CreateItem("B"));
        repo.Delete(first.Id);

        Assert.Single(snapshot);
        Assert.Same(first, snapshot[0]);
        Assert.Single(repo.GetAll());
    }

    // ---------- acces concurent ----------

    [Fact]
    public void ConcurrentAdds_WithDistinctIds_ShouldAllSucceed()
    {
        var repo = new InMemoryMenuItemRepository();

        Parallel.For(0, 1000, i => Assert.True(repo.Add(CreateItem($"Item {i}")).IsSuccess));

        Assert.Equal(1000, repo.GetAll().Count);
    }

    [Fact]
    public void ConcurrentReadsAndWrites_ShouldNotThrow()
    {
        var repo = new InMemoryMenuItemRepository();
        var seed = Enumerable.Range(0, 50).Select(i => CreateItem($"Item {i}")).ToList();
        seed.ForEach(i => repo.Add(i));

        var exception = Record.Exception(() => Parallel.For(0, 2000, n =>
        {
            var target = seed[n % seed.Count];

            switch (n % 4)
            {
                case 0: repo.GetAll(); break;
                case 1: repo.GetById(target.Id); break;
                case 2: repo.Update(target); break;
                default:
                    repo.Delete(target.Id);
                    repo.Add(target);
                    break;
            }
        }));

        Assert.Null(exception);
    }

    private static MenuItem CreateItem(string name = "Ciorbă de legume")
    {
        return MenuItem.Create(name, "Descriere", 12.5m, ["Ingredient"], []).Value;
    }
}
