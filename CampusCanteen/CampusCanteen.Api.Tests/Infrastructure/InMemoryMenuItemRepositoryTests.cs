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

        Assert.True(repo.Add(item));
        Assert.Same(item, repo.GetById(item.Id));
    }

    [Fact]
    public void Update_ExistingItem_ShouldReturnTrue_AndKeepNewState()
    {
        var repo = new InMemoryMenuItemRepository();
        var item = CreateItem();
        repo.Add(item);

        item.UpdateDetails("Ciorbă de burtă", "Nouă", 15m);

        Assert.True(repo.Update(item));
        Assert.Equal("Ciorbă de burtă", repo.GetById(item.Id)!.Name);
    }

    [Fact]
    public void Delete_ExistingItem_ShouldReturnTrue_AndRemoveIt()
    {
        var repo = new InMemoryMenuItemRepository();
        var item = CreateItem();
        repo.Add(item);

        Assert.True(repo.Delete(item.Id));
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

    // ---------- ID duplicat ----------

    [Fact]
    public void Add_WithDuplicateId_ShouldReturnFalse_AndKeepOriginal()
    {
        var repo = new InMemoryMenuItemRepository();
        var original = new MenuItem(Guid.NewGuid(), "Original", "Desc", 10m, ["Ingredient"], []);
        var duplicate = new MenuItem(original.Id, "Duplicat", "Desc", 20m, ["Ingredient"], []);

        Assert.True(repo.Add(original));
        Assert.False(repo.Add(duplicate));

        Assert.Single(repo.GetAll());
        Assert.Equal("Original", repo.GetById(original.Id)!.Name);
    }

    // ---------- resurse inexistente ----------

    [Fact]
    public void GetById_WhenMissing_ShouldReturnNull()
    {
        var repo = new InMemoryMenuItemRepository();

        Assert.Null(repo.GetById(Guid.NewGuid()));
    }

    [Fact]
    public void Update_WhenMissing_ShouldReturnFalse_WithoutException()
    {
        var repo = new InMemoryMenuItemRepository();

        Assert.False(repo.Update(CreateItem()));
    }

    [Fact]
    public void Delete_WhenMissing_ShouldReturnFalse_WithoutException()
    {
        var repo = new InMemoryMenuItemRepository();

        Assert.False(repo.Delete(Guid.NewGuid()));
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

        Parallel.For(0, 1000, _ => Assert.True(repo.Add(CreateItem())));

        Assert.Equal(1000, repo.GetAll().Count);
    }

    [Fact]
    public void ConcurrentAdds_WithSameId_ExactlyOneShouldWin()
    {
        var repo = new InMemoryMenuItemRepository();
        var id = Guid.NewGuid();
        int wins = 0;

        Parallel.For(0, 200, i =>
        {
            var item = new MenuItem(id, $"Item {i}", "Desc", 10m, ["Ingredient"], []);
            if (repo.Add(item))
            {
                Interlocked.Increment(ref wins);
            }
        });

        Assert.Equal(1, wins);
        Assert.Single(repo.GetAll());
    }

    [Fact]
    public void ConcurrentReadsAndWrites_ShouldNotThrow()
    {
        var repo = new InMemoryMenuItemRepository();
        var seed = Enumerable.Range(0, 50).Select(_ => CreateItem()).ToList();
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
        return new MenuItem(Guid.NewGuid(), name, "Descriere", 12.5m, ["Ingredient"], []);
    }
}