using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Features.MenuItems.CreateMenuItem;
using CampusCanteen.Api.Tests.Fakes;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Features.MenuItems.CreateMenuItem;

public class CreateMenuItemHandlerTests
{
    [Fact]
    public async Task Given_ValidCommand_When_Handling_Then_StoresNormalizedItemAndReturnsId()
    {
        var repository = new FakeMenuItemRepository();
        var handler = new CreateMenuItemHandler(repository);
        var command = new CreateMenuItemCommand("  Soup  ", " Vegetable soup ", 12.345m, ["Carrot"], ["Celery"]);

        var result = await handler.HandleAsync(command);

        result.IsSuccess.Should().BeTrue();
        var stored = repository.Items.Should().ContainSingle().Subject;
        result.Value.Id.Should().Be(stored.Id);
        stored.Title.Should().Be("Soup");
        stored.Description.Should().Be("Vegetable soup");
        stored.Price.Should().Be(12.34m);
        stored.Ingredients.Should().Equal("Carrot");
        stored.Allergens.Should().Equal("Celery");
    }

    [Fact]
    public async Task Given_BlankTitle_When_Handling_Then_ReturnsValidationErrorAndStoresNothing()
    {
        var repository = new FakeMenuItemRepository();
        var handler = new CreateMenuItemHandler(repository);

        var result = await handler.HandleAsync(new CreateMenuItemCommand("  ", "Description", 10m, ["Carrot"], []));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("MenuItem.EmptyTitle");
        result.Error.Type.Should().Be(ErrorType.Validation);
        repository.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_NullIngredients_When_Handling_Then_ReturnsValidationErrorAndStoresNothing()
    {
        var repository = new FakeMenuItemRepository();
        var handler = new CreateMenuItemHandler(repository);

        var result = await handler.HandleAsync(new CreateMenuItemCommand("Soup", "Description", 10m, null, []));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("MenuItem.NullIngredients");
        repository.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_NullAllergens_When_Handling_Then_ReturnsValidationErrorAndStoresNothing()
    {
        var repository = new FakeMenuItemRepository();
        var handler = new CreateMenuItemHandler(repository);

        var result = await handler.HandleAsync(new CreateMenuItemCommand("Soup", "Description", 10m, ["Carrot"], null));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("MenuItem.NullAllergens");
        repository.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_RepositoryReportsConflict_When_Handling_Then_ReturnsAlreadyExistsConflict()
    {
        var repository = new FakeMenuItemRepository { AddFailure = Error.Conflict("Storage.Duplicate", "Duplicate key.") };
        var handler = new CreateMenuItemHandler(repository);

        var result = await handler.HandleAsync(new CreateMenuItemCommand("Soup", "Description", 10m, ["Carrot"], []));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("MenuItem.AlreadyExists");
        result.Error.Type.Should().Be(ErrorType.Conflict);
        repository.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_RepositoryReportsNonConflictFailure_When_Handling_Then_ReturnsRepositoryError()
    {
        var failure = Error.Validation("Storage.Invalid", "Item rejected.");
        var repository = new FakeMenuItemRepository { AddFailure = failure };
        var handler = new CreateMenuItemHandler(repository);

        var result = await handler.HandleAsync(new CreateMenuItemCommand("Soup", "Description", 10m, ["Carrot"], []));

        result.IsFailure.Should().BeTrue();
        result.Error.Should().BeSameAs(failure);
        repository.Items.Should().BeEmpty();
    }
}
