using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Features.MenuItems.GetMenuItemById;
using CampusCanteen.Api.Tests.Fakes;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Features.MenuItems.GetMenuItemById;

public class GetMenuItemByIdHandlerTests
{
    [Fact]
    public async Task Given_ExistingItem_When_Handling_Then_ReturnsItemDetails()
    {
        var item = MenuItem.Create("Pizza", "Margherita", 25.5m, ["Flour", "Mozzarella"], ["Gluten"]).Value;
        var repository = new FakeMenuItemRepository(item);
        var handler = new GetMenuItemByIdHandler(repository);

        var result = await handler.HandleAsync(new GetMenuItemByIdQuery(item.Id));

        result.IsSuccess.Should().BeTrue();
        result.Value.Id.Should().Be(item.Id);
        result.Value.Title.Should().Be("Pizza");
        result.Value.Description.Should().Be("Margherita");
        result.Value.Price.Should().Be(25.5m);
        result.Value.Ingredients.Should().Equal("Flour", "Mozzarella");
        result.Value.Allergens.Should().Equal("Gluten");
        repository.Items.Should().ContainSingle().Which.Should().BeSameAs(item);
    }

    [Fact]
    public async Task Given_MissingItem_When_Handling_Then_ReturnsNotFound()
    {
        var repository = new FakeMenuItemRepository();
        var handler = new GetMenuItemByIdHandler(repository);

        var result = await handler.HandleAsync(new GetMenuItemByIdQuery(Guid.Parse("7d3a9c51-4e26-48b0-a572-1f8c6d2e9b99")));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("MenuItem.NotFound");
        result.Error.Type.Should().Be(ErrorType.NotFound);
    }
}
