using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Infrastructure;

namespace CampusCanteen.Api.Tests.Domain;

public class ResultValidationTests
{
    [Fact]
    public void Repositories_WithNullEntity_ReturnValidationFailures()
    {
        var items = new InMemoryMenuItemRepository();
        var menus = new InMemoryDailyMenuRepository();
        var alternateMenus = new CampusCanteen.Api.Repositories.InMemoryDailyMenuRepository();

        var results = new[]
        {
            items.Add(null!), items.Update(null!),
            menus.Add(null!), menus.Update(null!),
            alternateMenus.Add(null!), alternateMenus.Update(null!)
        };

        Assert.All(results, result =>
        {
            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
        });
        Assert.Empty(items.GetAll());
        Assert.Empty(menus.GetAll());
    }

    [Fact]
    public void Repository_DistinguishesConflictFromNotFound()
    {
        var repository = new InMemoryMenuItemRepository();
        var item = MenuItem.Create("Soup", "", 10m, ["Carrot"], []).Value!;

        Assert.True(repository.Add(item).IsSuccess);
        Assert.Equal(ErrorType.Conflict, repository.Add(item).Error.Type);
        Assert.Equal(ErrorType.NotFound, repository.Delete(Guid.Parse("7d3a9c51-4e26-48b0-a572-1f8c6d2e9b99")).Error.Type);
        Assert.Same(item, repository.GetById(item.Id));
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
