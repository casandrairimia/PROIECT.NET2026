using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Features.KitchenOrders.MarkOrderNoShow;
using CampusCanteen.Api.Tests.Fakes;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Features.KitchenOrders.MarkOrderNoShow;

public class MarkOrderNoShowHandlerTests
{
    [Fact]
    public async Task Given_PlacedOrder_When_Handling_Then_ChangesStatusAndKeepsPreparationData()
    {
        var item = KitchenOrderTestData.CreateItem();
        var menu = KitchenOrderTestData.CreateMenu(item);
        var window = KitchenOrderTestData.CreateWindow();
        var order = KitchenOrderTestData.CreateOrder(menu, window);
        var repository = new FakeOrderRepository(order);
        var handler = new MarkOrderNoShowHandler(repository, new ManualTimeProvider(window.EndsAt));

        var result = await handler.HandleAsync(new MarkOrderNoShowCommand(order.Id));

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeTrue();
        repository.Orders.Should().ContainSingle().Which.Status.Should().Be(OrderStatus.NoShow);
        order.Version.Should().Be(1);
        order.Lines.Should().ContainSingle().Which.Quantity.Should().Be(1);
        order.TotalPrice.Should().Be(12m);
        menu.Entries[0].AvailableStock.Should().Be(100);
        window.BookedCount.Should().Be(0);
    }

    [Theory]
    [InlineData(OrderStatus.Cancelled)]
    [InlineData(OrderStatus.PickedUp)]
    [InlineData(OrderStatus.NoShow)]
    public async Task Given_FinalStatus_When_Handling_Then_ReturnsConflictAndKeepsStatusAndVersion(OrderStatus status)
    {
        var menu = KitchenOrderTestData.CreateMenu(KitchenOrderTestData.CreateItem());
        var window = KitchenOrderTestData.CreateWindow();
        var order = KitchenOrderTestData.CreateOrder(menu, window, status);
        var repository = new FakeOrderRepository(order);
        var handler = new MarkOrderNoShowHandler(repository, new ManualTimeProvider(window.EndsAt));

        var result = await handler.HandleAsync(new MarkOrderNoShowCommand(order.Id));

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("Order.InvalidStatus");
        order.Status.Should().Be(status);
        order.Version.Should().Be(1);
        menu.Entries[0].AvailableStock.Should().Be(100);
    }

    [Fact]
    public async Task Given_UnknownOrder_When_Handling_Then_ReturnsNotFound()
    {
        var window = KitchenOrderTestData.CreateWindow();
        var repository = new FakeOrderRepository();
        var handler = new MarkOrderNoShowHandler(repository, new ManualTimeProvider(window.EndsAt));

        var result = await handler.HandleAsync(new MarkOrderNoShowCommand(Guid.NewGuid()));

        result.Error.Type.Should().Be(ErrorType.NotFound);
        result.Error.Code.Should().Be("Order.NotFound");
        repository.Orders.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_EmptyId_When_Handling_Then_ReturnsValidation()
    {
        var window = KitchenOrderTestData.CreateWindow();
        var repository = new FakeOrderRepository();
        var handler = new MarkOrderNoShowHandler(repository, new ManualTimeProvider(window.EndsAt));

        var result = await handler.HandleAsync(new MarkOrderNoShowCommand(Guid.Empty));

        result.Error.Type.Should().Be(ErrorType.Validation);
        result.Error.Code.Should().Be("Order.EmptyId");
        repository.Orders.Should().BeEmpty();
    }

    [Theory]
    [InlineData(ErrorType.Conflict)]
    [InlineData(ErrorType.NotFound)]
    [InlineData(ErrorType.Validation)]
    public async Task Given_SaveFailure_When_Handling_Then_PropagatesRepositoryError(ErrorType type)
    {
        var menu = KitchenOrderTestData.CreateMenu(KitchenOrderTestData.CreateItem());
        var window = KitchenOrderTestData.CreateWindow();
        var order = KitchenOrderTestData.CreateOrder(menu, window);
        var failure = new Error("Order.SaveRejected", "The update was rejected.", type);
        var repository = new FakeOrderRepository(order) { UpdateFailure = failure };
        var handler = new MarkOrderNoShowHandler(repository, new ManualTimeProvider(window.EndsAt));

        var result = await handler.HandleAsync(new MarkOrderNoShowCommand(order.Id));

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(failure);
    }

    [Fact]
    public async Task Given_CancelledToken_When_Handling_Then_PropagatesCancellationAndKeepsStatus()
    {
        var menu = KitchenOrderTestData.CreateMenu(KitchenOrderTestData.CreateItem());
        var window = KitchenOrderTestData.CreateWindow();
        var order = KitchenOrderTestData.CreateOrder(menu, window);
        var repository = new FakeOrderRepository(order);
        var handler = new MarkOrderNoShowHandler(repository, new ManualTimeProvider(window.EndsAt));

        var action = () => handler.HandleAsync(new MarkOrderNoShowCommand(order.Id), new CancellationToken(true));

        await action.Should().ThrowAsync<OperationCanceledException>();
        order.Status.Should().Be(OrderStatus.Placed);
        order.Version.Should().Be(0);
    }

    [Fact]
    public async Task Given_OneTickBeforeWindowEnd_When_Handling_Then_RefusesNoShowWithoutChangingOrder()
    {
        var menu = KitchenOrderTestData.CreateMenu(KitchenOrderTestData.CreateItem());
        var window = KitchenOrderTestData.CreateWindow();
        var order = KitchenOrderTestData.CreateOrder(menu, window);
        var repository = new FakeOrderRepository(order);
        var clock = new ManualTimeProvider(window.EndsAt.AddTicks(-1));
        var handler = new MarkOrderNoShowHandler(repository, clock);

        var result = await handler.HandleAsync(new MarkOrderNoShowCommand(order.Id));

        result.Error.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("Order.PickupNotEnded");
        order.Status.Should().Be(OrderStatus.Placed);
        order.Version.Should().Be(0);
        menu.Entries[0].AvailableStock.Should().Be(100);
    }

    [Fact]
    public async Task Given_AfterWindowEndWithAnotherOffset_When_Handling_Then_MarksNoShow()
    {
        var menu = KitchenOrderTestData.CreateMenu(KitchenOrderTestData.CreateItem());
        var window = KitchenOrderTestData.CreateWindow();
        var order = KitchenOrderTestData.CreateOrder(menu, window);
        var repository = new FakeOrderRepository(order);
        var clock = new ManualTimeProvider(window.EndsAt.AddMinutes(1).ToOffset(TimeSpan.FromHours(2)));
        var handler = new MarkOrderNoShowHandler(repository, clock);

        var result = await handler.HandleAsync(new MarkOrderNoShowCommand(order.Id));

        result.IsSuccess.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.NoShow);
        order.Version.Should().Be(1);
    }

    [Fact]
    public async Task Given_ReadFailure_When_Handling_Then_PropagatesErrorWithoutChangingOrder()
    {
        var menu = KitchenOrderTestData.CreateMenu(KitchenOrderTestData.CreateItem());
        var window = KitchenOrderTestData.CreateWindow();
        var order = KitchenOrderTestData.CreateOrder(menu, window);
        var error = Error.Conflict("Order.ReadConflict", "Read rejected.");
        var repository = new FakeOrderRepository(order) { ReadFailure = error };
        var handler = new MarkOrderNoShowHandler(repository, new ManualTimeProvider(window.EndsAt));

        var result = await handler.HandleAsync(new MarkOrderNoShowCommand(order.Id));

        result.Error.Should().Be(error);
        order.Status.Should().Be(OrderStatus.Placed);
        order.Version.Should().Be(0);
    }
}
