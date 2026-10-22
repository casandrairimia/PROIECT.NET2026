using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;

namespace CampusCanteen.Api.Tests.Domain;

public class MenuItemDeletionPolicyTests
{
    [Fact]
    public void GivenUnreferencedMenuItem_WhenDeletionIsChecked_ThenAllowsDeletion()
    {
        var menu = new DailyMenu(new Guid("a17c4e92-6b35-4d81-9f20-7a3c5e8b1d01"), new DateOnly(2026, 10, 21), new TimeOnly(10, 0));
        menu.AddEntry(new DailyMenuEntry(
            new Guid("c9b26a54-1d87-43f0-a6e2-5b8d0c7f2a02"),
            new Guid("e4a63b19-82d7-4c05-bf31-6d9a2e7c3f03"), 10));

        MenuItemDeletionPolicy.EnsureCanDelete(new Guid("5f8d2c71-a943-46e0-b135-9c7a4d6e8f04"), [menu]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenMenuItemReferencedByDraftOrPublishedMenu_WhenDeletionIsChecked_ThenRejectsDeletion(bool published)
    {
        var itemId = new Guid("e4a63b19-82d7-4c05-bf31-6d9a2e7c3f03");
        var menu = new DailyMenu(new Guid("a17c4e92-6b35-4d81-9f20-7a3c5e8b1d01"), new DateOnly(2026, 10, 21), new TimeOnly(10, 0));
        menu.AddEntry(new DailyMenuEntry(
            new Guid("c9b26a54-1d87-43f0-a6e2-5b8d0c7f2a02"), itemId, 10));
        if (published)
            menu.Publish();

        Assert.Throws<InvalidOperationException>(() => MenuItemDeletionPolicy.EnsureCanDelete(itemId, [menu]));
        Assert.Single(menu.Entries);
    }
}
