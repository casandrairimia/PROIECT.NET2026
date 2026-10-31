using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Features.KitchenOrders.GetKitchenOrders;
using CampusCanteen.Api.Tests.Fakes;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Features.KitchenOrders.GetKitchenOrders;

public class GetKitchenOrdersHandlerTests
{
    [Fact]
    public async Task Given_ExistingWindowWithoutOrders_When_Listing_Then_ReturnsWindowAndEmptyOrders()
    {
        var window = KitchenOrderTestData.CreateWindow();
        var handler = new GetKitchenOrdersHandler(new FakePickupWindowRepository(window),
            new FakeOrderReadRepository(), KitchenOrderTestData.Lookup([]));

        var result = await handler.HandleAsync(new GetKitchenOrdersQuery(window.StartsAt));

        result.IsSuccess.Should().BeTrue();
        result.Value.PickupWindowId.Should().Be(window.Id);
        result.Value.StartsAt.Should().Be(window.StartsAt);
        result.Value.EndsAt.Should().Be(window.EndsAt);
        result.Value.Orders.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_OrdersInTwoWindows_When_Listing_Then_ReturnsOnlyRequestedWindowWithPreparationDetails()
    {
        var soup = KitchenOrderTestData.CreateItem();
        var salad = KitchenOrderTestData.CreateItem("Salad");
        var menu = KitchenOrderTestData.CreateMenu(soup, salad);
        var window = KitchenOrderTestData.CreateWindow();
        var otherWindow = KitchenOrderTestData.CreateWindow(15);
        var earlier = KitchenOrderTestData.CreateOrder(menu, window,
            lines: [(menu.Entries[0].Id, 2), (menu.Entries[1].Id, 3)]);
        var later = KitchenOrderTestData.CreateOrder(menu, window, minute: 5);
        var other = KitchenOrderTestData.CreateOrder(menu, otherWindow);
        var handler = new GetKitchenOrdersHandler(new FakePickupWindowRepository(window, otherWindow),
            new FakeOrderReadRepository(later, other, earlier), KitchenOrderTestData.Lookup([menu], soup, salad));

        var result = await handler.HandleAsync(new GetKitchenOrdersQuery(window.StartsAt.ToOffset(TimeSpan.FromHours(2))));

        result.IsSuccess.Should().BeTrue();
        result.Value.Orders.Select(order => order.Id).Should().Equal(earlier.Id, later.Id);
        var response = result.Value.Orders[0];
        response.StudentId.Should().Be(earlier.StudentId);
        response.Status.Should().Be(OrderStatus.Placed);
        response.Lines.Select(line => line.Name).Should().Equal("Soup", "Salad");
        response.Lines.Select(line => line.Quantity).Should().Equal(2, 3);
        response.Lines[0].MenuItemId.Should().Be(soup.Id);
        response.Lines[0].Ingredients.Should().Equal("Vegetables");
        response.Lines[0].Allergens.Should().Equal("Celery");
        menu.Entries.Select(entry => entry.AvailableStock).Should().Equal(100, 100);
        window.BookedCount.Should().Be(0);
        earlier.Status.Should().Be(OrderStatus.Placed);
    }

    [Theory]
    [InlineData(OrderStatus.Cancelled)]
    [InlineData(OrderStatus.PickedUp)]
    [InlineData(OrderStatus.NoShow)]
    public async Task Given_OrderWithStatus_When_Listing_Then_PreservesStatusAndIncludesOrder(OrderStatus status)
    {
        var item = KitchenOrderTestData.CreateItem();
        var menu = KitchenOrderTestData.CreateMenu(item);
        var window = KitchenOrderTestData.CreateWindow();
        var order = KitchenOrderTestData.CreateOrder(menu, window, status);
        var handler = new GetKitchenOrdersHandler(new FakePickupWindowRepository(window),
            new FakeOrderReadRepository(order), KitchenOrderTestData.Lookup([menu], item));

        var result = await handler.HandleAsync(new GetKitchenOrdersQuery(window.StartsAt));

        result.IsSuccess.Should().BeTrue();
        result.Value.Orders.Should().ContainSingle().Which.Status.Should().Be(status);
        order.Status.Should().Be(status);
    }

    [Fact]
    public async Task Given_UnknownWindow_When_Listing_Then_ReturnsNotFound()
    {
        var handler = new GetKitchenOrdersHandler(new FakePickupWindowRepository(),
            new FakeOrderReadRepository(), KitchenOrderTestData.Lookup([]));

        var result = await handler.HandleAsync(new GetKitchenOrdersQuery(KitchenOrderTestData.StartsAt));

        result.Error.Type.Should().Be(ErrorType.NotFound);
        result.Error.Code.Should().Be("PickupWindow.NotFound");
    }

    [Fact]
    public async Task Given_DefaultStart_When_Listing_Then_ReturnsValidation()
    {
        var handler = new GetKitchenOrdersHandler(new FakePickupWindowRepository(),
            new FakeOrderReadRepository(), KitchenOrderTestData.Lookup([]));

        var result = await handler.HandleAsync(new GetKitchenOrdersQuery(default));

        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public async Task Given_CancelledToken_When_Listing_Then_PropagatesCancellation()
    {
        var handler = new GetKitchenOrdersHandler(new FakePickupWindowRepository(),
            new FakeOrderReadRepository(), KitchenOrderTestData.Lookup([]));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var action = () => handler.HandleAsync(new GetKitchenOrdersQuery(KitchenOrderTestData.StartsAt), cancellation.Token);

        await action.Should().ThrowAsync<OperationCanceledException>();
    }
}
