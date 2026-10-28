using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenuById;
using CampusCanteen.Api.Tests.Fakes;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Features.DailyMenus.GetDailyMenuById;

public class GetDailyMenuByIdHandlerTests
{
    private static readonly Guid MenuItemId = Guid.Parse("e4a63b19-82d7-4c05-bf31-6d9a2e7c3f03");

    [Fact]
    public async Task Given_ExistingMenuWithReservation_When_Handling_Then_ReturnsMenuAndEntryStockWithoutChangingIt()
    {
        var menu = DailyMenu.Create(new DateOnly(2026, 10, 21), new TimeOnly(10, 0)).Value;
        var entry = DailyMenuEntry.Create(MenuItemId, 20).Value;
        menu.AddEntry(entry);
        menu.Publish();
        menu.ReservePortions(entry.Id, 5);
        var handler = new GetDailyMenuByIdHandler(new FakeDailyMenuRepository(menu));

        var result = await handler.HandleAsync(new GetDailyMenuByIdQuery(menu.Id));

        result.IsSuccess.Should().BeTrue();
        result.Value.Id.Should().Be(menu.Id);
        result.Value.Date.Should().Be(new DateOnly(2026, 10, 21));
        result.Value.OrderCutoff.Should().Be(new TimeOnly(10, 0));
        result.Value.IsPublished.Should().BeTrue();
        result.Value.Entries.Should().ContainSingle()
            .Which.Should().Be(new DailyMenuEntryResponse(entry.Id, MenuItemId, 20, 15, 1));
        entry.AvailableStock.Should().Be(15);
        entry.Version.Should().Be(1);
    }

    [Fact]
    public async Task Given_EmptyId_When_Handling_Then_ReturnsValidationError()
    {
        var handler = new GetDailyMenuByIdHandler(new FakeDailyMenuRepository());

        var result = await handler.HandleAsync(new GetDailyMenuByIdQuery(Guid.Empty));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenu.EmptyId");
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public async Task Given_MissingMenu_When_Handling_Then_ReturnsNotFound()
    {
        var handler = new GetDailyMenuByIdHandler(new FakeDailyMenuRepository());

        var result = await handler.HandleAsync(new GetDailyMenuByIdQuery(Guid.Parse("7d3a9c51-4e26-48b0-a572-1f8c6d2e9b99")));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("DailyMenu.NotFound");
        result.Error.Type.Should().Be(ErrorType.NotFound);
    }
}
