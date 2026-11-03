using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Features.KitchenOrders.GetKitchenPortionsSummary;
using CampusCanteen.Api.Tests.Fakes;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Features.KitchenOrders.GetKitchenPortionsSummary;

public class GetKitchenPortionsSummaryHandlerTests
{
    [Fact]
    public async Task Given_WindowWithoutOrders_When_Summarizing_Then_ReturnsEmptyItems()
    {
        var window = KitchenOrderTestData.CreateWindow();
        var handler = new GetKitchenPortionsSummaryHandler(new FakePickupWindowRepository(window),
            new FakeOrderReadRepository(), KitchenOrderTestData.Lookup([]));

        var result = await handler.HandleAsync(new GetKitchenPortionsSummaryQuery(window.StartsAt));

        result.IsSuccess.Should().BeTrue();
        result.Value.PickupWindowId.Should().Be(window.Id);
        result.Value.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_SameDishInDifferentMenusAndStatuses_When_Summarizing_Then_AggregatesNonCancelledPortionsOnly()
    {
        var soup = KitchenOrderTestData.CreateItem();
        var salad = KitchenOrderTestData.CreateItem("Salad");
        var firstMenu = KitchenOrderTestData.CreateMenu(soup, salad);
        var secondMenu = KitchenOrderTestData.CreateMenu(soup);
        var window = KitchenOrderTestData.CreateWindow();
        var otherWindow = KitchenOrderTestData.CreateWindow(15);
        var placed = KitchenOrderTestData.CreateOrder(firstMenu, window,
            lines: [(firstMenu.Entries[0].Id, 2), (firstMenu.Entries[1].Id, 3)]);
        var pickedUp = KitchenOrderTestData.CreateOrder(secondMenu, window, OrderStatus.PickedUp,
            lines: [(secondMenu.Entries[0].Id, 4)]);
        var noShow = KitchenOrderTestData.CreateOrder(firstMenu, window, OrderStatus.NoShow);
        var cancelled = KitchenOrderTestData.CreateOrder(firstMenu, window, OrderStatus.Cancelled,
            lines: [(firstMenu.Entries[0].Id, 50)]);
        var other = KitchenOrderTestData.CreateOrder(firstMenu, otherWindow,
            lines: [(firstMenu.Entries[0].Id, 20)]);
        var reader = new FakeOrderReadRepository(placed, pickedUp, noShow, cancelled, other);
        var handler = new GetKitchenPortionsSummaryHandler(new FakePickupWindowRepository(window, otherWindow),
            reader, KitchenOrderTestData.Lookup([firstMenu, secondMenu], soup, salad));

        var result = await handler.HandleAsync(new GetKitchenPortionsSummaryQuery(window.StartsAt));

        result.IsSuccess.Should().BeTrue();
        result.Value.Items.Select(item => item.Name).Should().Equal("Salad", "Soup");
        result.Value.Items.Select(item => item.Portions).Should().Equal(3L, 7L);
        result.Value.Items[1].MenuItemId.Should().Be(soup.Id);
        firstMenu.Entries.Select(entry => entry.AvailableStock).Should().Equal(100, 100);
        window.BookedCount.Should().Be(0);
        cancelled.Status.Should().Be(OrderStatus.Cancelled);
        pickedUp.Status.Should().Be(OrderStatus.PickedUp);
        noShow.Status.Should().Be(OrderStatus.NoShow);
        reader.Orders.Should().HaveCount(5);
    }

    [Fact]
    public async Task Given_OnlyCancelledOrdersWithUnavailableMenus_When_Summarizing_Then_ReturnsEmptyWithoutResolvingDishes()
    {
        var item = KitchenOrderTestData.CreateItem();
        var menu = KitchenOrderTestData.CreateMenu(item);
        var window = KitchenOrderTestData.CreateWindow();
        var order = KitchenOrderTestData.CreateOrder(menu, window, OrderStatus.Cancelled);
        var handler = new GetKitchenPortionsSummaryHandler(new FakePickupWindowRepository(window),
            new FakeOrderReadRepository(order), KitchenOrderTestData.Lookup([]));

        var result = await handler.HandleAsync(new GetKitchenPortionsSummaryQuery(window.StartsAt));

        result.IsSuccess.Should().BeTrue();
        result.Value.Items.Should().BeEmpty();
        order.Status.Should().Be(OrderStatus.Cancelled);
    }

    [Fact]
    public async Task Given_UnknownWindow_When_Summarizing_Then_ReturnsNotFound()
    {
        var handler = new GetKitchenPortionsSummaryHandler(new FakePickupWindowRepository(),
            new FakeOrderReadRepository(), KitchenOrderTestData.Lookup([]));

        var result = await handler.HandleAsync(new GetKitchenPortionsSummaryQuery(KitchenOrderTestData.StartsAt));

        result.Error.Type.Should().Be(ErrorType.NotFound);
    }

    [Fact]
    public async Task Given_DefaultStart_When_Summarizing_Then_ReturnsValidation()
    {
        var handler = new GetKitchenPortionsSummaryHandler(new FakePickupWindowRepository(),
            new FakeOrderReadRepository(), KitchenOrderTestData.Lookup([]));

        var result = await handler.HandleAsync(new GetKitchenPortionsSummaryQuery(default));

        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public async Task Given_CancelledToken_When_Summarizing_Then_PropagatesCancellation()
    {
        var handler = new GetKitchenPortionsSummaryHandler(new FakePickupWindowRepository(),
            new FakeOrderReadRepository(), KitchenOrderTestData.Lookup([]));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var action = () => handler.HandleAsync(new GetKitchenPortionsSummaryQuery(KitchenOrderTestData.StartsAt), cancellation.Token);

        await action.Should().ThrowAsync<OperationCanceledException>();
    }
}
