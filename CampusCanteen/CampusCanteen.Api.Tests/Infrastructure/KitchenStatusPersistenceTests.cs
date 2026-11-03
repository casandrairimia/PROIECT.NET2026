using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Features.KitchenOrders.MarkOrderNoShow;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Infrastructure.Repositories;
using CampusCanteen.Api.Tests.Fakes;
using CampusCanteen.Api.Tests.IntegrationTests;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Tests.Infrastructure;

public class KitchenStatusPersistenceTests
{
    [Fact]
    public async Task Given_CompetingStatusUpdate_When_SavingNoShow_Then_ReturnsConflictAndKeepsWinner()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var seed = await IntegrationTestData.SeedOrderingDataAsync(factory);
        var order = await IntegrationTestData.SeedOrderAsync(factory, seed);
        var staleDb = factory.CreateScopedService<CampusCanteenDbContext>();
        var repository = new EfOrderRepository(staleDb);
        await repository.GetByIdForUpdateAsync(order.Id);
        var winnerDb = factory.CreateScopedService<CampusCanteenDbContext>();
        var winner = await winnerDb.Orders.SingleAsync(value => value.Id == order.Id);
        _ = winner.MarkPickedUp().Value;
        await winnerDb.SaveChangesAsync();
        var before = await IntegrationTestData.ReadOrderStateAsync(factory);
        var handler = new MarkOrderNoShowHandler(repository, new ManualTimeProvider(seed.Pickup.AddMinutes(15)));

        var result = await handler.HandleAsync(new MarkOrderNoShowCommand(order.Id));

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("Order.ConcurrencyConflict");
        staleDb.ChangeTracker.Entries().Should().BeEmpty();
        (await IntegrationTestData.ReadOrderStateAsync(factory)).Should().BeEquivalentTo(before);
        var stored = await factory.CreateScopedService<CampusCanteenDbContext>().Orders.AsNoTracking()
            .SingleAsync(value => value.Id == order.Id);
        stored.Status.Should().Be(OrderStatus.PickedUp);
        stored.Version.Should().Be(1);
    }
}
