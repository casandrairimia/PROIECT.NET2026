using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;
using CampusCanteen.Api.Tests.Fakes;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Features.DailyMenus.UpdateDailyMenu;

public class UpdateDailyMenuHandlerTests
{
    private static readonly DateOnly MenuDate = new(2026, 10, 21);
    private static readonly TimeOnly Cutoff = new(10, 0);
    private static readonly Guid UnknownId = Guid.Parse("7d3a9c51-4e26-48b0-a572-1f8c6d2e9b99");

    [Fact]
    public async Task Given_ExistingMenuAndKnownItems_When_Handling_Then_UpdatesMenuAndReturnsIt()
    {
        var item = CreateItem();
        var menu = CreateMenu();
        var menus = new FakeDailyMenuRepository(menu);
        var handler = new UpdateDailyMenuHandler(menus, new FakeMenuItemRepository(item), new NullWaitlistNotificationService());
        var newDate = new DateOnly(2026, 10, 22);
        var newCutoff = new TimeOnly(11, 30);

        var result = await handler.HandleAsync(
            new UpdateDailyMenuCommand(menu.Id, newDate, newCutoff, [new UpdateDailyMenuEntryCommand(item.Id, 15)]));

        result.IsSuccess.Should().BeTrue();
        var stored = menus.Menus.Should().ContainSingle().Subject;
        stored.Date.Should().Be(newDate);
        stored.OrderCutoff.Should().Be(newCutoff);
        var entry = stored.Entries.Should().ContainSingle().Subject;
        result.Value.Id.Should().Be(menu.Id);
        result.Value.Date.Should().Be(newDate);
        result.Value.OrderCutoff.Should().Be(newCutoff);
        result.Value.IsPublished.Should().BeFalse();
        result.Value.Entries.Should().ContainSingle()
            .Which.Should().Be(new UpdateDailyMenuEntryResponse(entry.Id, item.Id, 15, 15, 0));
    }

    [Fact]
    public async Task Given_MissingMenu_When_Handling_Then_ReturnsNotFound()
    {
        var item = CreateItem();
        var handler = new UpdateDailyMenuHandler(new FakeDailyMenuRepository(), new FakeMenuItemRepository(item), new NullWaitlistNotificationService());

        var result = await handler.HandleAsync(
            new UpdateDailyMenuCommand(UnknownId, MenuDate, Cutoff, [new UpdateDailyMenuEntryCommand(item.Id, 15)]));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenu.NotFound");
        result.Error.Type.Should().Be(ErrorType.NotFound);
    }

    [Fact]
    public async Task Given_NullEntries_When_Handling_Then_ReturnsValidationErrorAndKeepsMenu()
    {
        var menu = CreateMenu();
        var handler = new UpdateDailyMenuHandler(new FakeDailyMenuRepository(menu), new FakeMenuItemRepository(), new NullWaitlistNotificationService());

        var result = await handler.HandleAsync(new UpdateDailyMenuCommand(menu.Id, new DateOnly(2026, 10, 22), Cutoff, null));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("entries");
        result.Error.Message.Should().Be("Entries are required.");
        result.Error.Type.Should().Be(ErrorType.Validation);
        menu.Date.Should().Be(MenuDate);
    }

    [Fact]
    public async Task Given_NullEntryInList_When_Handling_Then_ReturnsValidationErrorAndKeepsMenu()
    {
        var item = CreateItem();
        var menu = CreateMenu();
        var handler = new UpdateDailyMenuHandler(new FakeDailyMenuRepository(menu), new FakeMenuItemRepository(item), new NullWaitlistNotificationService());

        var result = await handler.HandleAsync(new UpdateDailyMenuCommand(
            menu.Id, new DateOnly(2026, 10, 22), Cutoff, [new UpdateDailyMenuEntryCommand(item.Id, 15), null]));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("entries");
        result.Error.Message.Should().Be("Entries cannot contain null values.");
        result.Error.Type.Should().Be(ErrorType.Validation);
        menu.Date.Should().Be(MenuDate);
        menu.Entries.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_UnknownMenuItem_When_Handling_Then_ReturnsFieldValidationErrorAndKeepsMenu()
    {
        var item = CreateItem();
        var menu = CreateMenu();
        var handler = new UpdateDailyMenuHandler(new FakeDailyMenuRepository(menu), new FakeMenuItemRepository(item), new NullWaitlistNotificationService());

        var result = await handler.HandleAsync(new UpdateDailyMenuCommand(menu.Id, MenuDate, Cutoff,
            [new UpdateDailyMenuEntryCommand(item.Id, 15), new UpdateDailyMenuEntryCommand(UnknownId, 5)]));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("entries");
        result.Error.Type.Should().Be(ErrorType.Validation);
        result.Error.FieldErrors.Should().ContainKey("entries")
            .WhoseValue.Should().Equal($"Menu item {UnknownId} does not exist.");
        menu.Entries.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_DomainRuleViolation_When_Handling_Then_ReturnsDomainErrorAndKeepsMenu()
    {
        var item = CreateItem();
        var menu = CreateMenu();
        var handler = new UpdateDailyMenuHandler(new FakeDailyMenuRepository(menu), new FakeMenuItemRepository(item), new NullWaitlistNotificationService());

        var result = await handler.HandleAsync(new UpdateDailyMenuCommand(menu.Id, new DateOnly(2026, 10, 22), Cutoff,
            [new UpdateDailyMenuEntryCommand(item.Id, 15), new UpdateDailyMenuEntryCommand(item.Id, 5)]));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenu.DuplicateItem");
        result.Error.Type.Should().Be(ErrorType.Conflict);
        menu.Date.Should().Be(MenuDate);
        menu.Entries.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_RepositoryRejectsUpdate_When_Handling_Then_ReturnsRepositoryError()
    {
        var failure = Error.Conflict("Storage.Concurrency", "Menu was modified.");
        var item = CreateItem();
        var menu = CreateMenu();
        var menus = new FakeDailyMenuRepository(menu) { UpdateFailure = failure };
        var handler = new UpdateDailyMenuHandler(menus, new FakeMenuItemRepository(item), new NullWaitlistNotificationService());

        var result = await handler.HandleAsync(
            new UpdateDailyMenuCommand(menu.Id, MenuDate, Cutoff, [new UpdateDailyMenuEntryCommand(item.Id, 15)]));

        result.IsFailure.Should().BeTrue();
        result.Error.Should().BeSameAs(failure);
    }

    private static MenuItem CreateItem() =>
        MenuItem.Create("Soup", "Description", 10m, ["Carrot"], []).Value;

    private static DailyMenu CreateMenu() => DailyMenu.Create(MenuDate, Cutoff).Value;
}
