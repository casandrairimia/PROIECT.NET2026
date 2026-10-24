using CampusCanteen.Api.Domain.Orders;

namespace CampusCanteen.Api.Tests.Domain;

public class OrderLineTests
{
    [Fact]
    public void Create_StoresPriceSnapshotAndComputesSubtotal()
    {
        var entryId = new Guid("c9b26a54-1d87-43f0-a6e2-5b8d0c7f2a02");
        var line = OrderLine.Create(id, entryId, 3, 12.50m).Value!;

        Assert.NotEqual(Guid.Empty, line.Id);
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
        Assert.True((OrderLine.Create(new Guid("c9b26a54-1d87-43f0-a6e2-5b8d0c7f2a02"), quantity, 10m)).IsFailure);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_WithNonPositivePrice_RejectsLine(int price)
    {
        Assert.True((OrderLine.Create(new Guid("c9b26a54-1d87-43f0-a6e2-5b8d0c7f2a02"), 1, price)).IsFailure);
    }

    [Fact]
    public void Create_WithOverflowingSubtotal_RejectsLine()
    {
        Assert.True((OrderLine.Create(new Guid("c9b26a54-1d87-43f0-a6e2-5b8d0c7f2a02")) 2, decimal.MaxValue)).IsFailure);
    }
}
