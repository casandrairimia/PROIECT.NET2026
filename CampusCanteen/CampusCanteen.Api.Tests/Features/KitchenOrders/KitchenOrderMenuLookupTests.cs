using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Orders;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Features.KitchenOrders;

public class KitchenOrderMenuLookupTests
{
    [Fact]
    public async Task Given_MissingDailyMenu_When_Resolving_Then_ReturnsConflict()
    {
        var item = KitchenOrderTestData.CreateItem();
        var menu = KitchenOrderTestData.CreateMenu(item);
        var order = KitchenOrderTestData.CreateOrder(menu, KitchenOrderTestData.CreateWindow());
        var lookup = KitchenOrderTestData.Lookup([], item);

        var result = await lookup.ResolveAsync([order], CancellationToken.None);

        result.Error.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("KitchenOrder.MenuMissing");
    }

    [Fact]
    public async Task Given_MissingEntry_When_Resolving_Then_ReturnsConflict()
    {
        var item = KitchenOrderTestData.CreateItem();
        var menu = KitchenOrderTestData.CreateMenu(item);
        var order = KitchenOrderTestData.CreateOrder(menu, KitchenOrderTestData.CreateWindow(),
            lines: [(Guid.Parse("f9db9dcb-270b-4482-b865-9fc92070dafe"), 1)]);
        var lookup = KitchenOrderTestData.Lookup([menu], item);

        var result = await lookup.ResolveAsync([order], CancellationToken.None);

        result.Error.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("KitchenOrder.EntryMissing");
    }

    [Fact]
    public async Task Given_MissingDish_When_Resolving_Then_ReturnsConflict()
    {
        var item = KitchenOrderTestData.CreateItem();
        var menu = KitchenOrderTestData.CreateMenu(item);
        var order = KitchenOrderTestData.CreateOrder(menu, KitchenOrderTestData.CreateWindow());
        var lookup = KitchenOrderTestData.Lookup([menu]);

        var result = await lookup.ResolveAsync([order], CancellationToken.None);

        result.Error.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("KitchenOrder.MenuItemMissing");
    }
}
