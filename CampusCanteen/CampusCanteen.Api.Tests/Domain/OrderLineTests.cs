using CampusCanteen.Api.Domain.Orders;

namespace CampusCanteen.Api.Tests.Domain;

public class OrderLineTests
{
    [Fact]
    public void Constructor_StoresPriceSnapshotAndComputesSubtotal()
    {
        var id = Guid.NewGuid();
        var entryId = Guid.NewGuid();
        var line = new OrderLine(id, entryId, 3, 12.50m);

        Assert.Equal(id, line.Id);
        Assert.Equal(entryId, line.DailyMenuEntryId);
        Assert.Equal(3, line.Quantity);
        Assert.Equal(12.50m, line.UnitPrice);
        Assert.Equal(37.50m, line.Subtotal);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Constructor_WithEmptyIdentity_RejectsLine(bool emptyLineId)
    {
        Assert.Throws<ArgumentException>(() => new OrderLine(
            emptyLineId ? Guid.Empty : Guid.NewGuid(),
            emptyLineId ? Guid.NewGuid() : Guid.Empty, 1, 10m));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_WithNonPositiveQuantity_RejectsLine(int quantity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new OrderLine(Guid.NewGuid(), Guid.NewGuid(), quantity, 10m));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_WithNonPositivePrice_RejectsLine(int price)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new OrderLine(Guid.NewGuid(), Guid.NewGuid(), 1, price));
    }

    [Fact]
    public void Constructor_WithOverflowingSubtotal_RejectsLine()
    {
        Assert.Throws<ArgumentException>(() =>
            new OrderLine(Guid.NewGuid(), Guid.NewGuid(), 2, decimal.MaxValue));
    }
}
