using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;

namespace CampusCanteen.Api.Tests.Domain;

public class MenuItemDeletionPolicyTests
{
    [Fact]
    public void EnsureCanDelete_WhenNotReferenced_AllowsDeletion()
    {
        var menu = DailyMenu.Create(Guid.NewGuid(), new DateOnly(2026, 10, 21), new TimeOnly(10, 0)).Value!;
        menu.AddEntry(DailyMenuEntry.Create(Guid.NewGuid(), Guid.NewGuid(), 10).Value!);

        Assert.True(MenuItemDeletionPolicy.EnsureCanDelete(Guid.NewGuid(), [menu]).IsSuccess);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EnsureCanDelete_WhenReferencedInDraftOrPublishedMenu_RejectsDeletion(bool published)
    {
        var itemId = Guid.NewGuid();
        var menu = DailyMenu.Create(Guid.NewGuid(), new DateOnly(2026, 10, 21), new TimeOnly(10, 0)).Value!;
        menu.AddEntry(DailyMenuEntry.Create(Guid.NewGuid(), itemId, 10).Value!);
        if (published)
            menu.Publish();

        var result = MenuItemDeletionPolicy.EnsureCanDelete(itemId, [menu]);
        Assert.True(result.IsFailure);
        Assert.Equal("MenuItem.ReferencedByDailyMenu", result.Error.Code);
        Assert.Single(menu.Entries);
    }
}
