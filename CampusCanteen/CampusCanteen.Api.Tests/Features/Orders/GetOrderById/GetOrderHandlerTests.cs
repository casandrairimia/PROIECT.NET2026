using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Features.Orders.GetOrders;
using CampusCanteen.Api.Tests.Fakes;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Features.Orders.GetOrderById;

public class GetOrderHandlerTests
{
    [Fact]
    public async Task Given_OwnOrder_When_Getting_Then_ReturnsOrderWithoutChangingState()
    {
        var studentId = Guid.NewGuid();
        var setup = OrderTestData.CreatePlacedOrder(studentId);
        var repository = new FakeOrderRepository(setup.Order);
        var handler = new GetOrderHandler(repository, new ManualTimeProvider(setup.Window.StartsAt.AddMinutes(1)));

        var result = await handler.HandleAsync(new GetOrderQuery(setup.Order.Id, studentId));

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEquivalentTo(new GetOrderResponse(
            setup.Order.Id, studentId, setup.Menu.Id, OrderTestData.Date,
            setup.Window.StartsAt, setup.Window.EndsAt, OrderTestData.PlacedAt,
            "Placed", 25m,
            [new GetOrderLineResponse(setup.Menu.Entries[0].Id, OrderTestData.OrderedQuantity, 12.50m)], setup.Order.PickupCode));
        setup.Order.Status.Should().Be(OrderStatus.Placed);
    }

    [Fact]
    public async Task Given_OtherStudentsOrder_When_Getting_Then_ReturnsNotFound()
    {
        var setup = OrderTestData.CreatePlacedOrder(Guid.NewGuid());
        var repository = new FakeOrderRepository(setup.Order);
        var handler = new GetOrderHandler(repository);

        var result = await handler.HandleAsync(new GetOrderQuery(setup.Order.Id, Guid.NewGuid()));

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.NotFound);
        result.Error.Code.Should().Be("Order.NotFound");
        result.Error.Message.Should().Be("Comanda nu există.");
        setup.Order.Status.Should().Be(OrderStatus.Placed);
    }

    [Fact]
    public async Task Given_UnknownOrder_When_Getting_Then_ReturnsNotFound()
    {
        var handler = new GetOrderHandler(new FakeOrderRepository());

        var result = await handler.HandleAsync(new GetOrderQuery(Guid.NewGuid(), Guid.NewGuid()));

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.NotFound);
        result.Error.Code.Should().Be("Order.NotFound");
    }

    [Fact]
    public async Task Given_RepositoryReadFailure_When_Getting_Then_ReturnsNotFound()
    {
        var studentId = Guid.NewGuid();
        var setup = OrderTestData.CreatePlacedOrder(studentId);
        var repository = new FakeOrderRepository(setup.Order)
        {
            ReadFailure = Error.Validation("Order.ReadFailed", "Read failed.")
        };
        var handler = new GetOrderHandler(repository);

        var result = await handler.HandleAsync(new GetOrderQuery(setup.Order.Id, studentId));

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.NotFound);
        result.Error.Code.Should().Be("Order.NotFound");
    }
}
