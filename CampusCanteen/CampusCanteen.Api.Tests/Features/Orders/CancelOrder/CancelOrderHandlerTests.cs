using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Features.Orders.CancelOrder;
using CampusCanteen.Api.Tests.Fakes;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Features.Orders.CancelOrder;

public class CancelOrderHandlerTests
{
    [Fact]
    public async Task Given_OwnPlacedOrderBeforeDeadline_When_Cancelling_Then_CancelsAndReleasesStockAndWindow()
    {
        var studentId = Guid.NewGuid();
        var setup = OrderTestData.CreatePlacedOrder(studentId);
        var handler = new CancelOrderHandler(new FakeOrderRepository(setup.Order),
            new FakeDailyMenuRepository(setup.Menu), new ManualTimeProvider(OrderTestData.BeforeDeadline), new NullWaitlistNotificationService());

        var result = await handler.HandleAsync(new CancelOrderCommand(setup.Order.Id, studentId));

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEquivalentTo(new CancelOrderResponse(setup.Order.Id, "Cancelled"));
        setup.Order.Status.Should().Be(OrderStatus.Cancelled);
        setup.Menu.Entries[0].AvailableStock.Should().Be(OrderTestData.InitialStock);
        setup.Window.BookedCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_OtherStudentsOrder_When_Cancelling_Then_ReturnsNotFoundAndKeepsOrderStockAndWindow()
    {
        var setup = OrderTestData.CreatePlacedOrder(Guid.NewGuid());
        var handler = new CancelOrderHandler(new FakeOrderRepository(setup.Order),
            new FakeDailyMenuRepository(setup.Menu), new ManualTimeProvider(OrderTestData.BeforeDeadline), new NullWaitlistNotificationService());

        var result = await handler.HandleAsync(new CancelOrderCommand(setup.Order.Id, Guid.NewGuid()));

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.NotFound);
        result.Error.Code.Should().Be("Order.NotFound");
        result.Error.Message.Should().Be("Comanda nu există.");
        setup.Order.Status.Should().Be(OrderStatus.Placed);
        setup.Menu.Entries[0].AvailableStock.Should().Be(OrderTestData.InitialStock - OrderTestData.OrderedQuantity);
        setup.Window.BookedCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_UnknownOrder_When_Cancelling_Then_ReturnsNotFound()
    {
        var handler = new CancelOrderHandler(new FakeOrderRepository(),
            new FakeDailyMenuRepository(), new ManualTimeProvider(OrderTestData.BeforeDeadline), new NullWaitlistNotificationService());

        var result = await handler.HandleAsync(new CancelOrderCommand(Guid.NewGuid(), Guid.NewGuid()));

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.NotFound);
        result.Error.Code.Should().Be("Order.NotFound");
    }

    [Fact]
    public async Task Given_RepositoryReadFailure_When_Cancelling_Then_ReturnsRepositoryError()
    {
        var studentId = Guid.NewGuid();
        var setup = OrderTestData.CreatePlacedOrder(studentId);
        var readFailure = Error.Conflict("Order.ReadFailed", "Read failed.");
        var handler = new CancelOrderHandler(new FakeOrderRepository(setup.Order) { ReadFailure = readFailure },
            new FakeDailyMenuRepository(setup.Menu), new ManualTimeProvider(OrderTestData.BeforeDeadline), new NullWaitlistNotificationService());

        var result = await handler.HandleAsync(new CancelOrderCommand(setup.Order.Id, studentId));

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(readFailure);
        setup.Order.Status.Should().Be(OrderStatus.Placed);
    }

    [Fact]
    public async Task Given_OwnOrderWithMissingMenu_When_Cancelling_Then_ReturnsNotFoundAndKeepsOrder()
    {
        var studentId = Guid.NewGuid();
        var setup = OrderTestData.CreatePlacedOrder(studentId);
        var handler = new CancelOrderHandler(new FakeOrderRepository(setup.Order),
            new FakeDailyMenuRepository(), new ManualTimeProvider(OrderTestData.BeforeDeadline), new NullWaitlistNotificationService());

        var result = await handler.HandleAsync(new CancelOrderCommand(setup.Order.Id, studentId));

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.NotFound);
        result.Error.Code.Should().Be("Order.MenuNotFound");
        setup.Order.Status.Should().Be(OrderStatus.Placed);
        setup.Window.BookedCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_OwnOrderAtDeadline_When_Cancelling_Then_ReturnsConflictAndKeepsStockAndWindow()
    {
        var studentId = Guid.NewGuid();
        var setup = OrderTestData.CreatePlacedOrder(studentId);
        var handler = new CancelOrderHandler(new FakeOrderRepository(setup.Order),
            new FakeDailyMenuRepository(setup.Menu), new ManualTimeProvider(OrderTestData.AtDeadline), new NullWaitlistNotificationService());

        var result = await handler.HandleAsync(new CancelOrderCommand(setup.Order.Id, studentId));

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("Order.CancellationClosed");
        setup.Order.Status.Should().Be(OrderStatus.Placed);
        setup.Menu.Entries[0].AvailableStock.Should().Be(OrderTestData.InitialStock - OrderTestData.OrderedQuantity);
        setup.Window.BookedCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_SaveFailure_When_Cancelling_Then_ReturnsRepositoryError()
    {
        var studentId = Guid.NewGuid();
        var setup = OrderTestData.CreatePlacedOrder(studentId);
        var saveFailure = Error.Conflict("Order.ConcurrencyConflict", "The order was changed.");
        var handler = new CancelOrderHandler(new FakeOrderRepository(setup.Order) { UpdateFailure = saveFailure },
            new FakeDailyMenuRepository(setup.Menu), new ManualTimeProvider(OrderTestData.BeforeDeadline), new NullWaitlistNotificationService());

        var result = await handler.HandleAsync(new CancelOrderCommand(setup.Order.Id, studentId));

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(saveFailure);
    }
}
