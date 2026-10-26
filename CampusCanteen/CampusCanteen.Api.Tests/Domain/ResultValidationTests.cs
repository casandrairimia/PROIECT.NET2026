using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Domain.Orders;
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

    [Fact]
    public void DeletionPolicy_WithNullMenus_ReturnsValidationFailure()
    {
        var result = MenuItemDeletionPolicy.EnsureCanDelete(Guid.Parse("7d3a9c51-4e26-48b0-a572-1f8c6d2e9b99"), null!);

        Assert.True(result.IsFailure);
        Assert.Equal("MenuItem.NullDailyMenus", result.Error.Code);
    }

    [Fact]
    public void UpdateMenu_WithDefaultDate_PreservesEntireMenu()
    {
        var date = new DateOnly(2026, 10, 21);
        var menu = DailyMenu.Create(date, new TimeOnly(10, 0)).Value!;
        var entry = DailyMenuEntry.Create(Guid.Parse("7d3a9c51-4e26-48b0-a572-1f8c6d2e9b99"), 10).Value!;
        Assert.True(menu.AddEntry(entry).IsSuccess);

        var result = menu.UpdateMenu(default, new TimeOnly(11, 0), []);

        Assert.True(result.IsFailure);
        Assert.Equal("DailyMenu.InvalidDate", result.Error.Code);
        Assert.Equal(date, menu.Date);
        Assert.Equal(new TimeOnly(10, 0), menu.OrderCutoff);
        Assert.Same(entry, Assert.Single(menu.Entries));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void OrderLine_WithMaximumPrice_HandlesOverflowWithoutExceptions(int quantity)
    {
        var result = OrderLine.Create(Guid.Parse("7d3a9c51-4e26-48b0-a572-1f8c6d2e9b99"), quantity, decimal.MaxValue);

        Assert.Equal(quantity == 1, result.IsSuccess);
        if (result.IsSuccess)
            Assert.Equal(decimal.MaxValue, result.Value.Subtotal);
        else
            Assert.Equal("OrderLine.TotalTooLarge", result.Error.Code);
    }
}
