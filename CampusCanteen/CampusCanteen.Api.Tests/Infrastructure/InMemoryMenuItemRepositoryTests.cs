using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Infrastructure;
using Xunit;

namespace CampusCanteen.Api.Tests.Infrastructure;

public class InMemoryMenuItemRepositoryTests
{
    // ---------- CRUD ----------

    [Fact]
    public void GivenNewItem_WhenAddedAndRetrievedById_ThenReturnsSameItem()
    {
        var repo = new InMemoryMenuItemRepository();
        var item = CreateItem();

        Assert.True(repo.Add(item));
        Assert.Same(item, repo.GetById(item.Id));
    }

    [Fact]
    public void GivenExistingItem_WhenUpdated_ThenReturnsTrueAndKeepsNewState()
    {
        var repo = new InMemoryMenuItemRepository();
        var item = CreateItem();
        repo.Add(item);

        item.UpdateDetails("Ciorbă de burtă", "Nouă", 15m);

        Assert.True(repo.Update(item));
        Assert.Equal("Ciorbă de burtă", repo.GetById(item.Id)!.Name);
    }

    [Fact]
    public void GivenExistingItem_WhenDeleted_ThenReturnsTrueAndRemovesIt()
    {
        var repo = new InMemoryMenuItemRepository();
        var item = CreateItem();
        repo.Add(item);

        Assert.True(repo.Delete(item.Id));
        Assert.Null(repo.GetById(item.Id));
    }

    [Fact]
    public void GivenRepositoryItems_WhenAllItemsAreRetrieved_ThenReturnsAllItems()
    {
        var repo = new InMemoryMenuItemRepository();
        repo.Add(CreateItem("A", 1));
        repo.Add(CreateItem("B", 2));

        Assert.Equal(2, repo.GetAll().Count);
    }

    // ---------- ID duplicat ----------

    [Fact]
    public void GivenDuplicateId_WhenItemIsAdded_ThenReturnsFalseAndKeepsOriginal()
    {
        var repo = new InMemoryMenuItemRepository();
        var original = new MenuItem(
            new Guid("a17c4e92-6b35-4d81-9f20-7a3c5e8b1d01"),
            "Original", "Desc", 10m, ["Ingredient"], []);
        var duplicate = new MenuItem(original.Id, "Duplicat", "Desc", 20m, ["Ingredient"], []);

        Assert.True(repo.Add(original));
        Assert.False(repo.Add(duplicate));

        Assert.Single(repo.GetAll());
        Assert.Equal("Original", repo.GetById(original.Id)!.Name);
    }

    // ---------- resurse inexistente ----------

    [Fact]
    public void GivenMissingId_WhenItemIsRetrievedById_ThenReturnsNull()
    {
        var repo = new InMemoryMenuItemRepository();

        Assert.Null(repo.GetById(new Guid("7d3a9c51-4e26-48b0-a572-1f8c6d2e9b99")));
    }

    [Fact]
    public void GivenMissingItem_WhenUpdated_ThenReturnsFalseWithoutException()
    {
        var repo = new InMemoryMenuItemRepository();

        Assert.False(repo.Update(CreateItem()));
    }

    [Fact]
    public void GivenMissingItem_WhenDeleted_ThenReturnsFalseWithoutException()
    {
        var repo = new InMemoryMenuItemRepository();

        Assert.False(repo.Delete(new Guid("7d3a9c51-4e26-48b0-a572-1f8c6d2e9b99")));
    }

    // ---------- snapshot ----------

    [Fact]
    public void GivenRepositoryChangesAfterRetrieval_WhenSnapshotIsInspected_ThenRemainsUnaffected()
    {
        var repo = new InMemoryMenuItemRepository();
        var first = CreateItem("A", 1);
        repo.Add(first);

        var snapshot = repo.GetAll();

        repo.Add(CreateItem("B", 2));
        repo.Delete(first.Id);

        Assert.Single(snapshot);
        Assert.Same(first, snapshot[0]);
        Assert.Single(repo.GetAll());
    }

    // ---------- acces concurent ----------

    [Fact]
    public void GivenConcurrentAddsWithDistinctIds_WhenItemsAreAdded_ThenAllSucceed()
    {
        var repo = new InMemoryMenuItemRepository();

        Parallel.For(0, 1000, i => Assert.True(repo.Add(CreateItem(id: i + 1))));

        Assert.Equal(1000, repo.GetAll().Count);
    }

    [Fact]
    public void GivenConcurrentAddsWithSameId_WhenItemsAreAdded_ThenExactlyOneSucceeds()
    {
        var repo = new InMemoryMenuItemRepository();
        var id = new Guid("a17c4e92-6b35-4d81-9f20-7a3c5e8b1d01");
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
    public void GivenConcurrentReadsAndWrites_WhenRepositoryIsAccessed_ThenNoExceptionIsThrown()
    {
        var repo = new InMemoryMenuItemRepository();
        var seed = Enumerable.Range(0, 50).Select(i => CreateItem(id: i + 1)).ToList();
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

    private static MenuItem CreateItem(string name = "Ciorbă de legume", int id = 1)
    {
        return new MenuItem(Guid.Parse($"c9b26a54-1d87-43f0-a6e2-5b8d0c7f{id:x4}"),
            name, "Descriere", 12.5m, ["Ingredient"], []);
    }
}