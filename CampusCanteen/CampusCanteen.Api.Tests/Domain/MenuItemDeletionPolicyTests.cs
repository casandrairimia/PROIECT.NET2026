using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;

namespace CampusCanteen.Api.Tests.Domain;

public class MenuItemDeletionPolicyTests
{
    [Fact]
    public void EnsureCanDelete_WhenNotReferenced_AllowsDeletion()
    {
        var menu = new DailyMenu(new DateOnly(2026, 10, 21), new TimeOnly(10, 0));
        menu.AddEntry(new DailyMenuEntry(new Guid("e4a63b19-82d7-4c05-bf31-6d9a2e7c3f03"), 10));

        MenuItemDeletionPolicy.EnsureCanDelete(new Guid("5f8d2c71-a943-46e0-b135-9c7a4d6e8f04"), [menu]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EnsureCanDelete_WhenReferencedInDraftOrPublishedMenu_RejectsDeletion(bool published)
    {
        var itemId = new Guid("e4a63b19-82d7-4c05-bf31-6d9a2e7c3f03");
        var menu = new DailyMenu(new DateOnly(2026, 10, 21), new TimeOnly(10, 0));
        menu.AddEntry(new DailyMenuEntry(itemId, 10));
        if (published)
            menu.Publish();

        Assert.Throws<InvalidOperationException>(() => MenuItemDeletionPolicy.EnsureCanDelete(itemId, [menu]));
        Assert.Single(menu.Entries);
    }
}
