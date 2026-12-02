using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Features.Reports.GetOrderReport;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Features.Reports.GetOrderReport;

public sealed class OrderReportCalculatorTests
{
    [Fact]
    public void Given_OrdersInPeriod_When_CalculatingReport_Then_AggregatesOrdersAndPortions()
    {
        var pastaId = Guid.NewGuid();
        var soupId = Guid.NewGuid();

        var orders = new[]
        {
            CreateOrder(
                new DateOnly(2026, 10, 10),
                OrderStatus.Placed,
                20m,
                new OrderReportLineData(pastaId, "Pasta", 2)),
            CreateOrder(
                new DateOnly(2026, 10, 11),
                OrderStatus.PickedUp,
                30m,
                new OrderReportLineData(pastaId, "Pasta", 3)),
            CreateOrder(
                new DateOnly(2026, 10, 12),
                OrderStatus.NoShow,
                5m,
                new OrderReportLineData(soupId, "Soup", 1)),
            CreateOrder(
                new DateOnly(2026, 11, 1),
                OrderStatus.Placed,
                200m,
                new OrderReportLineData(pastaId, "Pasta", 20))
        };

        var report = OrderReportCalculator.Calculate(
            new DateOnly(2026, 10, 1),
            new DateOnly(2026, 10, 31),
            orders);

        report.TotalOrders.Should().Be(3);
        report.OrdersByStatus.Should().BeEquivalentTo(new Dictionary<string, int>
        {
            ["Placed"] = 1,
            ["Ready"] = 0,
            ["Cancelled"] = 0,
            ["PickedUp"] = 1,
            ["NoShow"] = 1
        });
        report.TotalValue.Should().Be(55m);
        report.PortionsByMenuItem.Should().Equal(
            new OrderReportItemData(pastaId, "Pasta", 5),
            new OrderReportItemData(soupId, "Soup", 1));
        report.MostOrderedItems.Should().ContainSingle()
            .Which.Should().Be(new OrderReportItemData(pastaId, "Pasta", 5));
    }

    [Fact]
    public void Given_CancelledOrder_When_CalculatingReport_Then_CountsItButExcludesItsValueAndPortions()
    {
        var pastaId = Guid.NewGuid();
        var orders = new[]
        {
            CreateOrder(
                new DateOnly(2026, 10, 10),
                OrderStatus.Cancelled,
                40m,
                new OrderReportLineData(pastaId, "Pasta", 4))
        };

        var report = OrderReportCalculator.Calculate(
            new DateOnly(2026, 10, 1),
            new DateOnly(2026, 10, 31),
            orders);

        report.TotalOrders.Should().Be(1);
        report.OrdersByStatus["Cancelled"].Should().Be(1);
        report.TotalValue.Should().Be(0m);
        report.PortionsByMenuItem.Should().BeEmpty();
        report.MostOrderedItems.Should().BeEmpty();
    }

    [Fact]
    public void Given_NoOrdersInPeriod_When_CalculatingReport_Then_ReturnsZeroTotalsAndEmptyLists()
    {
        var orders = new[]
        {
            CreateOrder(
                new DateOnly(2026, 11, 1),
                OrderStatus.Placed,
                20m,
                new OrderReportLineData(Guid.NewGuid(), "Pasta", 2))
        };

        var report = OrderReportCalculator.Calculate(
            new DateOnly(2026, 10, 1),
            new DateOnly(2026, 10, 31),
            orders);

        report.TotalOrders.Should().Be(0);
        report.OrdersByStatus.Should().BeEquivalentTo(new Dictionary<string, int>
        {
            ["Placed"] = 0,
            ["Ready"] = 0,
            ["Cancelled"] = 0,
            ["PickedUp"] = 0,
            ["NoShow"] = 0
        });
        report.TotalValue.Should().Be(0m);
        report.PortionsByMenuItem.Should().BeEmpty();
        report.MostOrderedItems.Should().BeEmpty();
    }

    [Fact]
    public void Given_OrdersOnBothDateBoundaries_When_CalculatingReport_Then_IncludesBothOrders()
    {
        var pastaId = Guid.NewGuid();
        var orders = new[]
        {
            CreateOrder(
                new DateOnly(2026, 10, 1),
                OrderStatus.Placed,
                10m,
                new OrderReportLineData(pastaId, "Pasta", 1)),
            CreateOrder(
                new DateOnly(2026, 10, 31),
                OrderStatus.PickedUp,
                20m,
                new OrderReportLineData(pastaId, "Pasta", 2))
        };

        var report = OrderReportCalculator.Calculate(
            new DateOnly(2026, 10, 1),
            new DateOnly(2026, 10, 31),
            orders);

        report.TotalOrders.Should().Be(2);
        report.PortionsByMenuItem.Should().ContainSingle()
            .Which.Should().Be(new OrderReportItemData(pastaId, "Pasta", 3));
    }

    [Fact]
    public void Given_ItemsWithEqualHighestQuantity_When_CalculatingReport_Then_ReturnsAllTiedItemsAlphabetically()
    {
        var soupId = Guid.NewGuid();
        var pastaId = Guid.NewGuid();
        var orders = new[]
        {
            CreateOrder(
                new DateOnly(2026, 10, 10),
                OrderStatus.Placed,
                40m,
                new OrderReportLineData(soupId, "Soup", 4),
                new OrderReportLineData(pastaId, "Pasta", 4))
        };

        var report = OrderReportCalculator.Calculate(
            new DateOnly(2026, 10, 1),
            new DateOnly(2026, 10, 31),
            orders);

        report.MostOrderedItems.Should().Equal(
            new OrderReportItemData(pastaId, "Pasta", 4),
            new OrderReportItemData(soupId, "Soup", 4));
    }

    private static OrderReportOrderData CreateOrder(
        DateOnly menuDate,
        OrderStatus status,
        decimal totalPrice,
        params OrderReportLineData[] lines)
    {
        return new OrderReportOrderData(menuDate, status, totalPrice, lines);
    }
}
