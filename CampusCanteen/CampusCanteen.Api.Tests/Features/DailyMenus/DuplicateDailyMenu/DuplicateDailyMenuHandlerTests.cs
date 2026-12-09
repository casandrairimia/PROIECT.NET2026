using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Features.DailyMenus.DuplicateDailyMenu;
using CampusCanteen.Api.Tests.Fakes;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Features.DailyMenus.DuplicateDailyMenu;

public class DuplicateDailyMenuHandlerTests
{
    private static readonly DateOnly SourceDate = new(2026, 12, 10);
    private static readonly DateOnly TargetDate = new(2026, 12, 11);
    private static readonly TimeOnly Cutoff = new(10, 30);

    [Fact]
    public async Task GivenExistingMenu_WhenDuplicating_ThenCopiesItemsAndConfiguredStockAsUnpublishedMenu()
    {
        var source = CreateMenu(SourceDate, (Guid.NewGuid(), 8), (Guid.NewGuid(), 4));
        source.Publish().IsSuccess.Should().BeTrue();
        source.ReservePortions(source.Entries[0].Id, 3).IsSuccess.Should().BeTrue();
        var repository = new FakeDailyMenuRepository(source);
        var handler = new DuplicateDailyMenuHandler(repository);

        var result = await handler.HandleAsync(
            new DuplicateDailyMenuCommand(source.Id, TargetDate));

        result.IsSuccess.Should().BeTrue();
        result.Value.Id.Should().NotBe(source.Id);
        result.Value.Date.Should().Be(TargetDate);
        result.Value.OrderCutoff.Should().Be(Cutoff);
        result.Value.IsPublished.Should().BeFalse();
        result.Value.Entries.Should().HaveCount(2);
        result.Value.Entries.Select(entry => entry.MenuItemId)
            .Should().BeEquivalentTo(source.Entries.Select(entry => entry.MenuItemId));
        result.Value.Entries.Select(entry => entry.InitialStock)
            .Should().BeEquivalentTo([8, 4]);
        result.Value.Entries.Select(entry => entry.AvailableStock)
            .Should().BeEquivalentTo([8, 4]);
        result.Value.Entries.Select(entry => entry.Id)
            .Should().NotContain(source.Entries.Select(entry => entry.Id));
        repository.Menus.Should().HaveCount(2);
        source.Entries[0].AvailableStock.Should().Be(5);
    }

    [Fact]
    public async Task GivenMissingSourceMenu_WhenDuplicating_ThenReturnsNotFoundWithoutCreatingMenu()
    {
        var repository = new FakeDailyMenuRepository();
        var handler = new DuplicateDailyMenuHandler(repository);

        var result = await handler.HandleAsync(
            new DuplicateDailyMenuCommand(Guid.NewGuid(), TargetDate));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenu.NotFound");
        result.Error.Type.Should().Be(ErrorType.NotFound);
        repository.Menus.Should().BeEmpty();
    }

    [Fact]
    public async Task GivenExistingTargetDate_WhenDuplicating_ThenReturnsConflictWithoutCreatingMenu()
    {
        var source = CreateMenu(SourceDate, (Guid.NewGuid(), 8));
        var existingTarget = CreateMenu(TargetDate, (Guid.NewGuid(), 12));
        var repository = new FakeDailyMenuRepository(source, existingTarget);
        var handler = new DuplicateDailyMenuHandler(repository);

        var result = await handler.HandleAsync(
            new DuplicateDailyMenuCommand(source.Id, TargetDate));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenu.DateAlreadyExists");
        result.Error.Type.Should().Be(ErrorType.Conflict);
        repository.Menus.Should().HaveCount(2);
    }

    [Fact]
    public async Task GivenDefaultTargetDate_WhenDuplicating_ThenReturnsValidationError()
    {
        var source = CreateMenu(SourceDate, (Guid.NewGuid(), 8));
        var repository = new FakeDailyMenuRepository(source);
        var handler = new DuplicateDailyMenuHandler(repository);

        var result = await handler.HandleAsync(
            new DuplicateDailyMenuCommand(source.Id, default));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenu.InvalidDate");
        result.Error.Type.Should().Be(ErrorType.Validation);
        repository.Menus.Should().ContainSingle();
    }

    private static DailyMenu CreateMenu(
        DateOnly date,
        params (Guid MenuItemId, int Stock)[] entries)
    {
        var menu = DailyMenu.Create(date, Cutoff).Value;
        foreach (var (menuItemId, stock) in entries)
            menu.AddEntry(DailyMenuEntry.Create(menuItemId, stock).Value);
        return menu;
    }
}
