using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Infrastructure;
using Xunit;

namespace CampusCanteen.Api.Tests.Infrastructure;

public class InMemoryMenuItemRepositoryTests
{
    // ---------- CRUD ----------

    [Fact]
    public async Task GivenMenuItem_WhenAddingAndGettingById_ThenReturnsSameItem()
    {
        var repo = new InMemoryMenuItemRepository();
        var item = CreateItem();

        Assert.True((await repo.AddAsync(item)).IsSuccess);
        Assert.Same(item, await repo.GetByIdAsync(item.Id));
    }

    [Fact]
    public async Task GivenExistingMenuItem_WhenUpdatingRepository_ThenReturnsTrueAndKeepsNewState()
    {
        var repo = new InMemoryMenuItemRepository();
        var item = CreateItem();
        await repo.AddAsync(item);

        item.UpdateDetails("Ciorbă de burtă", "Nouă", 15m);

        Assert.True((await repo.UpdateAsync(item)).IsSuccess);
        Assert.Equal("Ciorbă de burtă", (await repo.GetByIdAsync(item.Id))!.Name);
    }

    [Fact]
    public async Task GivenExistingMenuItem_WhenDeletingFromRepository_ThenReturnsTrueAndRemovesIt()
    {
        var repo = new InMemoryMenuItemRepository();
        var item = CreateItem();
        await repo.AddAsync(item);

        Assert.True((await repo.DeleteAsync(item.Id)).IsSuccess);
        Assert.Null(await repo.GetByIdAsync(item.Id));
    }

    [Fact]
    public async Task GivenRepositoryWithItems_WhenGettingAllItems_ThenReturnsAllItems()
    {
        var repo = new InMemoryMenuItemRepository();
        await repo.AddAsync(CreateItem("A"));
        await repo.AddAsync(CreateItem("B"));

        Assert.Equal(2, (await repo.GetAllAsync()).Count);
    }

    [Fact]
    public void GivenMultipleMenuItems_WhenCreatingItems_ThenGeneratesDistinctIds()
    {
        Assert.NotEqual(CreateItem().Id, CreateItem().Id);
    }

    [Fact]
    public async Task Add_WithSameItemTwice_ReturnsConflictAndPreservesOriginal()
    {
        var repo = new InMemoryMenuItemRepository();
        var item = CreateItem();

        Assert.True((await repo.AddAsync(item)).IsSuccess);
        var duplicate = await repo.AddAsync(item);

        Assert.True(duplicate.IsFailure);
        Assert.Equal("MenuItem.DuplicateId", duplicate.Error.Code);
        Assert.Same(item, Assert.Single(await repo.GetAllAsync()));
    }

    [Fact]
    public async Task ConcurrentAdds_WithSameItem_ExactlyOneShouldWin()
    {
        var repo = new InMemoryMenuItemRepository();
        var item = CreateItem();
        var wins = 0;

        var results = await Task.WhenAll(Enumerable.Range(0, 200)
            .Select(_ => Task.Run(() => repo.AddAsync(item))));
        wins = results.Count(result => result.IsSuccess);

        Assert.Equal(1, wins);
        Assert.Same(item, Assert.Single(await repo.GetAllAsync()));
    }

    // ---------- resurse inexistente ----------

    [Fact]
    public async Task GivenMissingMenuItem_WhenGettingById_ThenReturnsNull()
    {
        var repo = new InMemoryMenuItemRepository();

        Assert.Null(await repo.GetByIdAsync(new Guid("7d3a9c51-4e26-48b0-a572-1f8c6d2e9b99")));
    }

    [Fact]
    public async Task GivenMissingMenuItem_WhenUpdatingRepository_ThenReturnsFalseWithoutException()
    {
        var repo = new InMemoryMenuItemRepository();

        Assert.False((await repo.UpdateAsync(CreateItem())).IsSuccess);
    }

    [Fact]
    public async Task GivenMissingMenuItem_WhenDeletingFromRepository_ThenReturnsFalseWithoutException()
    {
        var repo = new InMemoryMenuItemRepository();

        Assert.False((await repo.DeleteAsync(new Guid("7d3a9c51-4e26-48b0-a572-1f8c6d2e9b99"))).IsSuccess);
    }

    // ---------- snapshot ----------

    [Fact]
    public async Task GivenRepositorySnapshot_WhenRepositoryChangesLater_ThenSnapshotRemainsUnchanged()
    {
        var repo = new InMemoryMenuItemRepository();
        var first = CreateItem("A");
        await repo.AddAsync(first);

        var snapshot = await repo.GetAllAsync();

        await repo.AddAsync(CreateItem("B"));
        await repo.DeleteAsync(first.Id);

        Assert.Single(snapshot);
        Assert.Same(first, snapshot[0]);
        Assert.Single(await repo.GetAllAsync());
    }

    // ---------- acces concurent ----------

    [Fact]
    public async Task GivenDistinctMenuItems_WhenAddingConcurrently_ThenAllAddsSucceed()
    {
        var repo = new InMemoryMenuItemRepository();

        var results = await Task.WhenAll(Enumerable.Range(0, 1000)
            .Select(i => Task.Run(() => repo.AddAsync(CreateItem($"Item {i}")))));

        Assert.All(results, result => Assert.True(result.IsSuccess));
        Assert.Equal(1000, (await repo.GetAllAsync()).Count);
    }

    [Fact]
    public async Task GivenConcurrentReadsAndWrites_WhenAccessingRepository_ThenDoesNotThrow()
    {
        var repo = new InMemoryMenuItemRepository();
        var seed = Enumerable.Range(0, 50).Select(i => CreateItem($"Item {i}")).ToList();
        foreach (var item in seed)
            await repo.AddAsync(item);

        var exception = await Record.ExceptionAsync(async () => await Parallel.ForEachAsync(
            Enumerable.Range(0, 2000),
            async (n, cancellationToken) =>
        {
            var target = seed[n % seed.Count];

            switch (n % 4)
            {
                case 0: await repo.GetAllAsync(cancellationToken); break;
                case 1: await repo.GetByIdAsync(target.Id, cancellationToken); break;
                case 2: await repo.UpdateAsync(target, cancellationToken); break;
                default:
                    await repo.DeleteAsync(target.Id, cancellationToken);
                    await repo.AddAsync(target, cancellationToken);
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
