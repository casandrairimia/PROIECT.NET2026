using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;
using CampusCanteen.Api.Tests.Fakes;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Features.DailyMenus.GetDailyMenus;

public class GetDailyMenusHandlerTests
{
    [Fact]
    public async Task Given_NoMenus_When_Handling_Then_ReturnsEmptyList()
    {
        var handler = new GetDailyMenusHandler(new FakeDailyMenuRepository());

        var result = await handler.HandleAsync(new GetDailyMenusQuery());

        result.IsSuccess.Should().BeTrue();
        result.Value.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_SeveralMenus_When_Handling_Then_ReturnsMenusOrderedByDateWithEntries()
    {
        var menuItemId = Guid.Parse("e4a63b19-82d7-4c05-bf31-6d9a2e7c3f03");
        var later = DailyMenu.Create(new DateOnly(2026, 10, 22), new TimeOnly(11, 0)).Value;
        var earlier = DailyMenu.Create(new DateOnly(2026, 10, 21), new TimeOnly(10, 0)).Value;
        var entry = DailyMenuEntry.Create(menuItemId, 12).Value;
        earlier.AddEntry(entry);
        var repository = new FakeDailyMenuRepository(later, earlier);
        var handler = new GetDailyMenusHandler(repository);

        var result = await handler.HandleAsync(new GetDailyMenusQuery(IncludeDrafts: true));

        result.IsSuccess.Should().BeTrue();
        result.Value.Items.Select(menu => menu.Id).Should().Equal(earlier.Id, later.Id);
        var first = result.Value.Items[0];
        first.Date.Should().Be(new DateOnly(2026, 10, 21));
        first.OrderCutoff.Should().Be(new TimeOnly(10, 0));
        first.IsPublished.Should().BeFalse();
        first.Entries.Should().ContainSingle()
            .Which.Should().Be(new GetDailyMenusEntryResponse(entry.Id, menuItemId, 12, 12, 0));
        result.Value.Items[1].Entries.Should().BeEmpty();
        repository.Menus.Should().HaveCount(2);
        earlier.Entries.Should().ContainSingle();
    }
}
