using CampusCanteen.Api.Domain.Orders;

namespace CampusCanteen.Api.Tests.Domain;

public class OrderLineTests
{
    [Fact]
    public void Create_StoresPriceSnapshotAndComputesSubtotal()
    {
        var id = Guid.NewGuid();
        var entryId = Guid.NewGuid();
        var line = OrderLine.Create(id, entryId, 3, 12.50m).Value!;

        Assert.Equal(id, line.Id);
        Assert.Equal(entryId, line.DailyMenuEntryId);
        Assert.Equal(3, line.Quantity);
        Assert.Equal(12.50m, line.UnitPrice);
        Assert.Equal(37.50m, line.Subtotal);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Create_WithEmptyIdentity_RejectsLine(bool emptyLineId)
    {
        Assert.True((OrderLine.Create(
            emptyLineId ? Guid.Empty : Guid.NewGuid(),
            emptyLineId ? Guid.NewGuid() : Guid.Empty, 1, 10m)).IsFailure);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_WithNonPositiveQuantity_RejectsLine(int quantity)
    {
        Assert.True((OrderLine.Create(Guid.NewGuid(), Guid.NewGuid(), quantity, 10m)).IsFailure);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_WithNonPositivePrice_RejectsLine(int price)
    {
        Assert.True((OrderLine.Create(Guid.NewGuid(), Guid.NewGuid(), 1, price)).IsFailure);
    }

    [Fact]
    public void Create_WithOverflowingSubtotal_RejectsLine()
    {
        Assert.True((OrderLine.Create(Guid.NewGuid(), Guid.NewGuid(), 2, decimal.MaxValue)).IsFailure);
    }
}
