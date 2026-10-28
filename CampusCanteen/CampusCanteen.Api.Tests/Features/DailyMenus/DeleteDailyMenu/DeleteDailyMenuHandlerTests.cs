using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Features.DailyMenus.DeleteDailyMenu;
using CampusCanteen.Api.Tests.Fakes;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Features.DailyMenus.DeleteDailyMenu;

public class DeleteDailyMenuHandlerTests
{
    [Fact]
    public async Task Given_ExistingMenu_When_Handling_Then_DeletesMenu()
    {
        var menu = CreateMenu();
        var repository = new FakeDailyMenuRepository(menu);
        var handler = new DeleteDailyMenuHandler(repository);

        var result = await handler.HandleAsync(new DeleteDailyMenuCommand(menu.Id));

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeTrue();
        repository.Menus.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_MissingMenu_When_Handling_Then_ReturnsNotFoundAndKeepsMenus()
    {
        var repository = new FakeDailyMenuRepository(CreateMenu());
        var handler = new DeleteDailyMenuHandler(repository);

        var result = await handler.HandleAsync(new DeleteDailyMenuCommand(Guid.Parse("7d3a9c51-4e26-48b0-a572-1f8c6d2e9b99")));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenu.NotFound");
        result.Error.Type.Should().Be(ErrorType.NotFound);
        repository.Menus.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_RepositoryRejectsDeletion_When_Handling_Then_ReturnsRepositoryErrorAndKeepsMenu()
    {
        var failure = Error.Conflict("Storage.Locked", "Menu is locked.");
        var menu = CreateMenu();
        var repository = new FakeDailyMenuRepository(menu) { DeleteFailure = failure };
        var handler = new DeleteDailyMenuHandler(repository);

        var result = await handler.HandleAsync(new DeleteDailyMenuCommand(menu.Id));

        result.IsFailure.Should().BeTrue();
        result.Error.Should().BeSameAs(failure);
        repository.Menus.Should().ContainSingle().Which.Should().BeSameAs(menu);
    }

    private static DailyMenu CreateMenu() =>
        DailyMenu.Create(new DateOnly(2026, 10, 21), new TimeOnly(10, 0)).Value;
}
