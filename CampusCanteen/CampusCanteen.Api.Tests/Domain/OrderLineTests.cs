using CampusCanteen.Api.Domain.Orders;

namespace CampusCanteen.Api.Tests.Domain;

public class OrderLineTests
{
    [Fact]
    public void GivenValidOrderLineData_WhenCreatingOrderLine_ThenSnapshotsPriceAndComputesSubtotal()
    {
        var entryId = new Guid("c9b26a54-1d87-43f0-a6e2-5b8d0c7f2a02");
        var line = OrderLine.Create(entryId, 3, 12.50m).Value;

        Assert.NotEqual(Guid.Empty, line.Id);
        Assert.Equal(entryId, line.DailyMenuEntryId);
        Assert.Equal(3, line.Quantity);
        Assert.Equal(12.50m, line.UnitPrice);
        Assert.Equal(37.50m, line.Subtotal);
    }

    [Fact]
    public void GivenEmptyEntryId_WhenCreatingOrderLine_ThenRejectsLine()
    {
        Assert.True((OrderLine.Create(Guid.Empty, 1, 10m)).IsFailure);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void GivenNonPositiveQuantity_WhenCreatingOrderLine_ThenRejectsLine(int quantity)
    {
        Assert.True((OrderLine.Create(new Guid("c9b26a54-1d87-43f0-a6e2-5b8d0c7f2a02"), quantity, 10m)).IsFailure);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void GivenNonPositivePrice_WhenCreatingOrderLine_ThenRejectsLine(int price)
    {
        Assert.True((OrderLine.Create(new Guid("c9b26a54-1d87-43f0-a6e2-5b8d0c7f2a02"), 1, price)).IsFailure);
    }

    [Fact]
    public void GivenOverflowingSubtotal_WhenCreatingOrderLine_ThenRejectsLine()
    {
        Assert.True((OrderLine.Create(new Guid("c9b26a54-1d87-43f0-a6e2-5b8d0c7f2a02"), 2, decimal.MaxValue)).IsFailure);
    }
}
