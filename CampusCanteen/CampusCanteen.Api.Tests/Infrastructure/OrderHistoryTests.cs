using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Infrastructure.Repositories;

namespace CampusCanteen.Api.Tests.Infrastructure;

public sealed class OrderHistoryTests
{
    [Fact]
    public async Task Given_NoOrders_When_ReadingFilteredPage_Then_ReturnsEmptyPageAndZeroTotal()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        var result = await new EfOrderRepository(db).GetOrdersByStudentIdAsync(
            Guid.NewGuid(), OrderStatus.Placed, 2, 10);

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value.Orders);
        Assert.Equal(0, result.Value.TotalCount);
    }
}
