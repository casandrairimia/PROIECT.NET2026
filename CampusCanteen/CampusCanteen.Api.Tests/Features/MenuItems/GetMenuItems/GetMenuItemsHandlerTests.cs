using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Features.MenuItems.GetMenuItems;
using CampusCanteen.Api.Tests.Fakes;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Features.MenuItems.GetMenuItems;

public class GetMenuItemsHandlerTests
{
    [Fact]
    public async Task Given_NoItems_When_Handling_Then_ReturnsEmptyList()
    {
        var handler = new GetMenuItemsHandler(new FakeMenuItemRepository());

        var result = await handler.HandleAsync(new GetMenuItemsQuery());

        result.IsSuccess.Should().BeTrue();
        result.Value.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_SeveralItems_When_Handling_Then_ReturnsSummariesOrderedByNameIgnoringCase()
    {
        var cherry = CreateItem("cherry", 3m);
        var apple = CreateItem("Apple", 1m);
        var banana = CreateItem("banana", 2m);
        var repository = new FakeMenuItemRepository(cherry, apple, banana);
        var handler = new GetMenuItemsHandler(repository);

        var result = await handler.HandleAsync(new GetMenuItemsQuery());

        result.IsSuccess.Should().BeTrue();
        result.Value.Items.Select(item => item.Name).Should().Equal("Apple", "banana", "cherry");
        result.Value.Items[0].Should().Be(new GetMenuItemsResponse(apple.Id, "Apple", "Fruit", 1m));
        repository.Items.Should().HaveCount(3);
    }

    private static MenuItem CreateItem(string name, decimal price) =>
        MenuItem.Create(name, "Fruit", price, ["Fruit"], []).Value;
}
