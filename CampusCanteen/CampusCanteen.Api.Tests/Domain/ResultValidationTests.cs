using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Infrastructure;

namespace CampusCanteen.Api.Tests.Domain;

public class ResultValidationTests
{
    [Fact]
    public async Task Repositories_WithNullEntity_ReturnValidationFailures()
    {
        var items = new InMemoryMenuItemRepository();
        var menus = new InMemoryDailyMenuRepository();
        var alternateMenus = new CampusCanteen.Api.Repositories.InMemoryDailyMenuRepository();

        var results = new[]
        {
            items.AddAsync(null!), items.UpdateAsync(null!),
            menus.AddAsync(null!), menus.UpdateAsync(null!),
            alternateMenus.AddAsync(null!), alternateMenus.UpdateAsync(null!)
        };
        var awaitedResults = await Task.WhenAll(results);

        Assert.All(awaitedResults, result =>
        {
            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
        });
        Assert.Empty(await items.GetAllAsync());
        Assert.Empty(await menus.GetAllAsync());
    }

    [Fact]
    public async Task Repository_DistinguishesConflictFromNotFound()
    {
        var repository = new InMemoryMenuItemRepository();
        var item = MenuItem.Create("Soup", "", 10m, ["Carrot"], []).Value!;

        Assert.True((await repository.AddAsync(item)).IsSuccess);
        Assert.Equal(ErrorType.Conflict, (await repository.AddAsync(item)).Error.Type);
        Assert.Equal(ErrorType.NotFound, (await repository.DeleteAsync(Guid.Parse("7d3a9c51-4e26-48b0-a572-1f8c6d2e9b99"))).Error.Type);
        Assert.Same(item, await repository.GetByIdAsync(item.Id));
    }
}
