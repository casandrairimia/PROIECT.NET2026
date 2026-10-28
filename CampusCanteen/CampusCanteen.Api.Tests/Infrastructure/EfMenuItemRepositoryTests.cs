using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Tests.Infrastructure;

public class EfMenuItemRepositoryTests : IDisposable
{
    private readonly SqliteTestDatabase _database = new();

    [Fact]
    public async Task GivenNewMenuItem_WhenAddedAndReadInFreshContext_ThenAllValuesRoundTrip()
    {
        // Arrange
        var item = MenuItem.Create("Pilaf", "With chicken", 12.35m, ["Rice", "Chicken", "Rice"], []).Value;

        // Act
        var added = await AddAsync(item);

        // Assert
        added.IsSuccess.Should().BeTrue();
        await using var db = _database.CreateContext();
        var stored = await new EfMenuItemRepository(db).GetByIdAsync(item.Id);
        stored.Should().NotBeNull();
        stored!.Id.Should().Be(item.Id);
        stored.Title.Should().Be("Pilaf");
        stored.Description.Should().Be("With chicken");
        stored.Price.Should().Be(12.35m);
        stored.Ingredients.Should().Equal("Rice", "Chicken", "Rice");
        stored.Allergens.Should().BeEmpty();
    }

    [Fact]
    public async Task GivenExistingMenuItem_WhenAddingSameIdAgain_ThenReturnsDuplicateConflict()
    {
        // Arrange
        var item = CreateItem("Soup");
        await AddAsync(item);

        // Act
        var result = await AddAsync(item);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("MenuItem.DuplicateId");
        (await CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task GivenNullMenuItem_WhenAddingOrUpdating_ThenReturnsValidation()
    {
        // Arrange
        await using var db = _database.CreateContext();
        var repository = new EfMenuItemRepository(db);

        // Act
        var added = await repository.AddAsync(null!);
        var updated = await repository.UpdateAsync(null!);

        // Assert
        added.Error.Code.Should().Be("MenuItem.Required");
        updated.Error.Code.Should().Be("MenuItem.Required");
        added.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public async Task GivenMissingMenuItem_WhenUpdatingOrDeleting_ThenReturnsNotFoundAndWritesNothing()
    {
        // Arrange
        var item = CreateItem("Ghost");
        await using var db = _database.CreateContext();
        var repository = new EfMenuItemRepository(db);

        // Act
        var updated = await repository.UpdateAsync(item);
        var deleted = await repository.DeleteAsync(item.Id);

        // Assert
        updated.Error.Code.Should().Be("MenuItem.NotFound");
        deleted.Error.Code.Should().Be("MenuItem.NotFound");
        updated.Error.Type.Should().Be(ErrorType.NotFound);
        (await CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task GivenTrackedMenuItem_WhenUpdatingDetails_ThenFreshContextSeesChanges()
    {
        // Arrange
        var item = CreateItem("Soup");
        await AddAsync(item);

        // Act
        await using (var db = _database.CreateContext())
        {
            var repository = new EfMenuItemRepository(db);
            var loaded = await repository.GetByIdAsync(item.Id);
            loaded!.UpdateDetails("Tomato soup", "Hot", 9.99m);
            (await repository.UpdateAsync(loaded)).IsSuccess.Should().BeTrue();
        }

        // Assert
        var stored = await ReadAsync(item.Id);
        stored!.Title.Should().Be("Tomato soup");
        stored.Description.Should().Be("Hot");
        stored.Price.Should().Be(9.99m);
        stored.Ingredients.Should().Equal("Carrot");
    }

    [Fact]
    public async Task GivenDetachedMenuItem_WhenUpdating_ThenChangesArePersisted()
    {
        // Arrange
        var item = CreateItem("Soup");
        await AddAsync(item);
        item.UpdateDetails("Detached soup", null, 7.5m);

        // Act
        Result<bool> result;
        await using (var db = _database.CreateContext())
        {
            result = await new EfMenuItemRepository(db).UpdateAsync(item);
        }

        // Assert
        result.IsSuccess.Should().BeTrue();
        var stored = await ReadAsync(item.Id);
        stored!.Title.Should().Be("Detached soup");
        stored.Description.Should().BeEmpty();
        stored.Price.Should().Be(7.5m);
    }

    [Fact]
    public async Task GivenReturnedMenuItemMutatedWithoutWrite_WhenReadAgain_ThenStoredStateIsUnchanged()
    {
        // Arrange
        var item = CreateItem("Soup");
        await AddAsync(item);
        await using var db = _database.CreateContext();
        var repository = new EfMenuItemRepository(db);
        var loaded = await repository.GetByIdAsync(item.Id);

        // Act
        loaded!.UpdateDetails("Not saved", null, 1m);
        var reloaded = await repository.GetByIdAsync(item.Id);
        var all = await repository.GetAllAsync();

        // Assert
        reloaded!.Title.Should().Be("Soup");
        all.Single().Title.Should().Be("Soup");
        (await ReadAsync(item.Id))!.Title.Should().Be("Soup");
    }

    [Fact]
    public async Task GivenExistingMenuItem_WhenDeleted_ThenFreshContextCannotFindIt()
    {
        // Arrange
        var item = CreateItem("Soup");
        await AddAsync(item);

        // Act
        Result<bool> result;
        await using (var db = _database.CreateContext())
        {
            result = await new EfMenuItemRepository(db).DeleteAsync(item.Id);
        }

        // Assert
        result.IsSuccess.Should().BeTrue();
        (await ReadAsync(item.Id)).Should().BeNull();
    }

    [Fact]
    public async Task GivenTwoIndependentDatabases_WhenAddingToOne_ThenOtherStaysEmpty()
    {
        // Arrange
        using var other = new SqliteTestDatabase();

        // Act
        await AddAsync(CreateItem("Soup"));

        // Assert
        await using var otherDb = other.CreateContext();
        (await new EfMenuItemRepository(otherDb).GetAllAsync()).Should().BeEmpty();
        (await CountAsync()).Should().Be(1);
    }

    public void Dispose() => _database.Dispose();

    private static MenuItem CreateItem(string title) =>
        MenuItem.Create(title, "", 10m, ["Carrot"], ["Celery"]).Value;

    private async Task<Result<bool>> AddAsync(MenuItem item)
    {
        await using var db = _database.CreateContext();
        return await new EfMenuItemRepository(db).AddAsync(item);
    }

    private async Task<MenuItem?> ReadAsync(Guid id)
    {
        await using var db = _database.CreateContext();
        return await new EfMenuItemRepository(db).GetByIdAsync(id);
    }

    private async Task<int> CountAsync()
    {
        await using var db = _database.CreateContext();
        return await db.MenuItems.CountAsync();
    }
}
