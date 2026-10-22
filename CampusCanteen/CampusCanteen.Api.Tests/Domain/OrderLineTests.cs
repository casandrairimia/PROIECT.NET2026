using CampusCanteen.Api.Domain.Orders;

namespace CampusCanteen.Api.Tests.Domain;

public class OrderLineTests
{
    [Fact]
    public void GivenValidLineData_WhenConstructed_ThenStoresPriceSnapshotAndComputesSubtotal()
    {
        var id = new Guid("a17c4e92-6b35-4d81-9f20-7a3c5e8b1d01");
        var entryId = new Guid("c9b26a54-1d87-43f0-a6e2-5b8d0c7f2a02");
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
    public void GivenEmptyIdentity_WhenConstructed_ThenRejectsLine(bool emptyLineId)
    {
        Assert.Throws<ArgumentException>(() => new OrderLine(
            emptyLineId ? Guid.Empty : new Guid("a17c4e92-6b35-4d81-9f20-7a3c5e8b1d01"),
            emptyLineId ? new Guid("c9b26a54-1d87-43f0-a6e2-5b8d0c7f2a02") : Guid.Empty, 1, 10m));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void GivenNonPositiveQuantity_WhenConstructed_ThenRejectsLine(int quantity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new OrderLine(
                new Guid("a17c4e92-6b35-4d81-9f20-7a3c5e8b1d01"),
                new Guid("c9b26a54-1d87-43f0-a6e2-5b8d0c7f2a02"), quantity, 10m));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void GivenNonPositivePrice_WhenConstructed_ThenRejectsLine(int price)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new OrderLine(
                new Guid("a17c4e92-6b35-4d81-9f20-7a3c5e8b1d01"),
                new Guid("c9b26a54-1d87-43f0-a6e2-5b8d0c7f2a02"), 1, price));
    }

    [Fact]
    public void GivenOverflowingSubtotal_WhenConstructed_ThenRejectsLine()
    {
        Assert.Throws<ArgumentException>(() =>
            new OrderLine(
                new Guid("a17c4e92-6b35-4d81-9f20-7a3c5e8b1d01"),
                new Guid("c9b26a54-1d87-43f0-a6e2-5b8d0c7f2a02"), 2, decimal.MaxValue));
    }
}
