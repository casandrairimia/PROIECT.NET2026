using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;
using CampusCanteen.Api.Tests.Fakes;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Features.MenuItems.UpdateMenuItem;

public class UpdateMenuItemHandlerTests
{
    [Fact]
    public async Task Given_ExistingItemAndValidDetails_When_Handling_Then_UpdatesItemAndReturnsDetails()
    {
        var item = CreateItem();
        var repository = new FakeMenuItemRepository(item);
        var handler = new UpdateMenuItemHandler(repository);

        var result = await handler.HandleAsync(new UpdateMenuItemCommand(item.Id, "  New  ", null, 9.999m));

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(new UpdateMenuItemResponse(item.Id, "New", string.Empty, 10.00m));
        var stored = repository.Items.Should().ContainSingle().Subject;
        stored.Name.Should().Be("New");
        stored.Description.Should().BeEmpty();
        stored.Price.Should().Be(10.00m);
    }

    [Fact]
    public async Task Given_MissingItem_When_Handling_Then_ReturnsNotFound()
    {
        var item = CreateItem();
        var repository = new FakeMenuItemRepository(item);
        var handler = new UpdateMenuItemHandler(repository);

        var result = await handler.HandleAsync(
            new UpdateMenuItemCommand(Guid.Parse("7d3a9c51-4e26-48b0-a572-1f8c6d2e9b99"), "New", "New", 5m));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("MenuItem.NotFound");
        result.Error.Type.Should().Be(ErrorType.NotFound);
        item.Name.Should().Be("Original");
    }

    [Fact]
    public async Task Given_InvalidPrice_When_Handling_Then_ReturnsValidationErrorAndKeepsItem()
    {
        var item = CreateItem();
        var repository = new FakeMenuItemRepository(item);
        var handler = new UpdateMenuItemHandler(repository);

        var result = await handler.HandleAsync(new UpdateMenuItemCommand(item.Id, "New", "New", 0m));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("MenuItem.NormalizedPrice");
        result.Error.Type.Should().Be(ErrorType.Validation);
        item.Name.Should().Be("Original");
        item.Description.Should().Be("Desc");
        item.Price.Should().Be(10m);
    }

    [Fact]
    public async Task Given_RepositoryRejectsUpdate_When_Handling_Then_ReturnsRepositoryError()
    {
        var failure = Error.Conflict("Storage.Concurrency", "Item was modified.");
        var item = CreateItem();
        var repository = new FakeMenuItemRepository(item) { UpdateFailure = failure };
        var handler = new UpdateMenuItemHandler(repository);

        var result = await handler.HandleAsync(new UpdateMenuItemCommand(item.Id, "New", "New", 5m));

        result.IsFailure.Should().BeTrue();
        result.Error.Should().BeSameAs(failure);
    }

    private static MenuItem CreateItem() =>
        MenuItem.Create("Original", "Desc", 10m, ["Ingredient"], []).Value;
}
