using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Features.MenuItems.DeleteMenuItem;
using CampusCanteen.Api.Tests.Fakes;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Features.MenuItems.DeleteMenuItem;

public class DeleteMenuItemHandlerTests
{
    [Fact]
    public async Task Given_UnreferencedItem_When_Handling_Then_DeletesItem()
    {
        var item = CreateItem();
        var items = new FakeMenuItemRepository(item);
        var handler = new DeleteMenuItemHandler(items, new FakeDailyMenuRepository());

        var result = await handler.HandleAsync(new DeleteMenuItemCommand(item.Id));

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeTrue();
        items.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_MissingItem_When_Handling_Then_ReturnsNotFoundAndKeepsItems()
    {
        var item = CreateItem();
        var items = new FakeMenuItemRepository(item);
        var handler = new DeleteMenuItemHandler(items, new FakeDailyMenuRepository());

        var result = await handler.HandleAsync(new DeleteMenuItemCommand(Guid.Parse("7d3a9c51-4e26-48b0-a572-1f8c6d2e9b99")));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("MenuItem.NotFound");
        result.Error.Type.Should().Be(ErrorType.NotFound);
        items.Items.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_ItemReferencedByDailyMenu_When_Handling_Then_ReturnsConflictAndKeepsItem()
    {
        var item = CreateItem();
        var menu = DailyMenu.Create(new DateOnly(2026, 10, 21), new TimeOnly(10, 0)).Value;
        menu.AddEntry(DailyMenuEntry.Create(item.Id, 10).Value);
        var items = new FakeMenuItemRepository(item);
        var handler = new DeleteMenuItemHandler(items, new FakeDailyMenuRepository(menu));

        var result = await handler.HandleAsync(new DeleteMenuItemCommand(item.Id));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("MenuItem.ReferencedByDailyMenu");
        result.Error.Type.Should().Be(ErrorType.Conflict);
        items.Items.Should().ContainSingle().Which.Should().BeSameAs(item);
    }

    [Fact]
    public async Task Given_RepositoryRejectsDeletion_When_Handling_Then_ReturnsRepositoryErrorAndKeepsItem()
    {
        var failure = Error.Conflict("Storage.Locked", "Item is locked.");
        var item = CreateItem();
        var items = new FakeMenuItemRepository(item) { DeleteFailure = failure };
        var handler = new DeleteMenuItemHandler(items, new FakeDailyMenuRepository());

        var result = await handler.HandleAsync(new DeleteMenuItemCommand(item.Id));

        result.IsFailure.Should().BeTrue();
        result.Error.Should().BeSameAs(failure);
        items.Items.Should().ContainSingle();
    }

    private static MenuItem CreateItem() =>
        MenuItem.Create("Soup", "Description", 10m, ["Carrot"], []).Value;
}
