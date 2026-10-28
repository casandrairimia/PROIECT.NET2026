using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Domain.MenuItems;

public class MenuItemDeletionPolicyTests
{
    private static readonly Guid ReferencedItemId = Guid.Parse("e4a63b19-82d7-4c05-bf31-6d9a2e7c3f03");
    private static readonly Guid UnreferencedItemId = Guid.Parse("5f8d2c71-a943-46e0-b135-9c7a4d6e8f04");

    [Fact]
    public void Given_UnreferencedMenuItem_When_EnsuringCanDelete_Then_AllowsDeletion()
    {
        var menu = CreateMenuReferencing(ReferencedItemId);

        var result = MenuItemDeletionPolicy.EnsureCanDelete(UnreferencedItemId, [menu]);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Given_NoDailyMenus_When_EnsuringCanDelete_Then_AllowsDeletion()
    {
        var result = MenuItemDeletionPolicy.EnsureCanDelete(UnreferencedItemId, []);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Given_MenuItemReferencedByDraftMenu_When_EnsuringCanDelete_Then_ReturnsConflict()
    {
        var menu = CreateMenuReferencing(ReferencedItemId);

        var result = MenuItemDeletionPolicy.EnsureCanDelete(ReferencedItemId, [menu]);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("MenuItem.ReferencedByDailyMenu");
        result.Error.Type.Should().Be(ErrorType.Conflict);
        menu.Entries.Should().ContainSingle();
    }

    [Fact]
    public void Given_MenuItemReferencedByPublishedMenu_When_EnsuringCanDelete_Then_ReturnsConflict()
    {
        var menu = CreateMenuReferencing(ReferencedItemId);
        menu.Publish();

        var result = MenuItemDeletionPolicy.EnsureCanDelete(ReferencedItemId, [menu]);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("MenuItem.ReferencedByDailyMenu");
        result.Error.Type.Should().Be(ErrorType.Conflict);
    }

    [Fact]
    public void Given_MenuItemReferencedByLaterMenu_When_EnsuringCanDelete_Then_ReturnsConflict()
    {
        var unrelatedMenu = CreateMenuReferencing(UnreferencedItemId);
        var referencingMenu = CreateMenuReferencing(ReferencedItemId);

        var result = MenuItemDeletionPolicy.EnsureCanDelete(ReferencedItemId, [unrelatedMenu, referencingMenu]);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("MenuItem.ReferencedByDailyMenu");
    }

    [Fact]
    public void Given_NullDailyMenus_When_EnsuringCanDelete_Then_ReturnsValidationError()
    {
        var result = MenuItemDeletionPolicy.EnsureCanDelete(ReferencedItemId, null!);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("MenuItem.NullDailyMenus");
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    private static DailyMenu CreateMenuReferencing(Guid menuItemId)
    {
        var menu = DailyMenu.Create(new DateOnly(2026, 10, 21), new TimeOnly(10, 0)).Value;
        menu.AddEntry(DailyMenuEntry.Create(menuItemId, 10).Value);
        return menu;
    }
}
