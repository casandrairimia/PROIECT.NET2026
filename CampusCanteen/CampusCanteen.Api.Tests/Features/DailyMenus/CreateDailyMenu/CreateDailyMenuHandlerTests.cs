using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Features.DailyMenus.CreateDailyMenu;
using CampusCanteen.Api.Tests.Fakes;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Features.DailyMenus.CreateDailyMenu;

public class CreateDailyMenuHandlerTests
{
    private static readonly DateOnly MenuDate = new(2026, 10, 21);
    private static readonly TimeOnly Cutoff = new(10, 0);

    [Fact]
    public async Task Given_ValidCommand_When_Handling_Then_StoresUnpublishedMenuAndReturnsIt()
    {
        var repository = new FakeDailyMenuRepository();
        var handler = new CreateDailyMenuHandler(repository);

        var result = await handler.HandleAsync(new CreateDailyMenuCommand(MenuDate, Cutoff));

        result.IsSuccess.Should().BeTrue();
        var stored = repository.Menus.Should().ContainSingle().Subject;
        result.Value.Should().Be(new CreateDailyMenuResponse(stored.Id, MenuDate, Cutoff, false));
        stored.Entries.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_DefaultDate_When_Handling_Then_ReturnsValidationErrorAndStoresNothing()
    {
        var repository = new FakeDailyMenuRepository();
        var handler = new CreateDailyMenuHandler(repository);

        var result = await handler.HandleAsync(new CreateDailyMenuCommand(default, Cutoff));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenu.InvalidDate");
        result.Error.Type.Should().Be(ErrorType.Validation);
        repository.Menus.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_RepositoryReportsConflict_When_Handling_Then_ReturnsAlreadyExistsConflict()
    {
        var repository = new FakeDailyMenuRepository { AddFailure = Error.Conflict("Storage.Duplicate", "Duplicate key.") };
        var handler = new CreateDailyMenuHandler(repository);

        var result = await handler.HandleAsync(new CreateDailyMenuCommand(MenuDate, Cutoff));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenu.AlreadyExists");
        result.Error.Type.Should().Be(ErrorType.Conflict);
        repository.Menus.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_RepositoryReportsNonConflictFailure_When_Handling_Then_ReturnsRepositoryError()
    {
        var failure = Error.Validation("Storage.Invalid", "Menu rejected.");
        var repository = new FakeDailyMenuRepository { AddFailure = failure };
        var handler = new CreateDailyMenuHandler(repository);

        var result = await handler.HandleAsync(new CreateDailyMenuCommand(MenuDate, Cutoff));

        result.IsFailure.Should().BeTrue();
        result.Error.Should().BeSameAs(failure);
        repository.Menus.Should().BeEmpty();
    }
}
