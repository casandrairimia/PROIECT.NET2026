using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;

namespace CampusCanteen.Api.Tests.Domain;

public class MenuItemDeletionPolicyTests
{
    [Fact]
    public void GivenUnreferencedMenuItem_WhenEnsuringCanDelete_ThenAllowsDeletion()
    {
        var menu = DailyMenu.Create(new DateOnly(2026, 10, 21), new TimeOnly(10, 0)).Value;
        menu.AddEntry(DailyMenuEntry.Create(new Guid("e4a63b19-82d7-4c05-bf31-6d9a2e7c3f03"), 10).Value);

        Assert.True(MenuItemDeletionPolicy.EnsureCanDelete(new Guid("5f8d2c71-a943-46e0-b135-9c7a4d6e8f04"), [menu]).IsSuccess);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenMenuItemReferencedInDraftOrPublishedMenu_WhenEnsuringCanDelete_ThenRejectsDeletion(bool published)
    {
        var itemId = new Guid("e4a63b19-82d7-4c05-bf31-6d9a2e7c3f03");
        var menu = DailyMenu.Create(new DateOnly(2026, 10, 21), new TimeOnly(10, 0)).Value;
        menu.AddEntry(DailyMenuEntry.Create(itemId, 10).Value);
        if (published)
            menu.Publish();

        var result = MenuItemDeletionPolicy.EnsureCanDelete(itemId, [menu]);
        Assert.True(result.IsFailure);
        Assert.Equal("MenuItem.ReferencedByDailyMenu", result.Error.Code);
        Assert.Single(menu.Entries);
    }
}
