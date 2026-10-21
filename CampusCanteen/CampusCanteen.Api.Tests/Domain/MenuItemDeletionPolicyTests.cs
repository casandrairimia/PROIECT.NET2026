using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;

namespace CampusCanteen.Api.Tests.Domain;

public class MenuItemDeletionPolicyTests
{
    [Fact]
    public void EnsureCanDelete_WhenNotReferenced_AllowsDeletion()
    {
        var menu = new DailyMenu(Guid.NewGuid(), new DateOnly(2026, 10, 21), new TimeOnly(10, 0));
        menu.AddEntry(new DailyMenuEntry(Guid.NewGuid(), Guid.NewGuid(), 10));

        MenuItemDeletionPolicy.EnsureCanDelete(Guid.NewGuid(), [menu]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EnsureCanDelete_WhenReferencedInDraftOrPublishedMenu_RejectsDeletion(bool published)
    {
        var itemId = Guid.NewGuid();
        var menu = new DailyMenu(Guid.NewGuid(), new DateOnly(2026, 10, 21), new TimeOnly(10, 0));
        menu.AddEntry(new DailyMenuEntry(Guid.NewGuid(), itemId, 10));
        if (published)
            menu.Publish();

        Assert.Throws<InvalidOperationException>(() => MenuItemDeletionPolicy.EnsureCanDelete(itemId, [menu]));
        Assert.Single(menu.Entries);
    }
}
