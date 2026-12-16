using CampusCanteen.Api.Domain.Reviews;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Infrastructure.Repositories;
using CampusCanteen.Api.Tests.IntegrationTests;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Infrastructure;

public sealed class EfMenuItemReviewRepositoryTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 3, 12, 0, 0, TimeSpan.Zero);

    // Skips the handler's check, so the unique index alone must reject the duplicate.
    [Fact]
    public async Task Given_StoredReview_When_AddingDuplicate_Then_ReturnsConflictAndLeavesContextUsable()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var studentId = Guid.NewGuid();
        var soup = await IntegrationTestData.SeedMenuItemAsync(factory);
        var pasta = await IntegrationTestData.SeedMenuItemAsync(factory, "Pasta");
        var existing = await IntegrationTestData.SeedReviewAsync(factory, studentId, soup.Id, 4, null, Now);
        var repository = new EfMenuItemReviewRepository(factory.CreateScopedService<CampusCanteenDbContext>());
        var another = MenuItemReview.Create(studentId, pasta.Id, 3, null, Now).Value;

        var duplicate = await repository.AddAsync(MenuItemReview.Create(studentId, soup.Id, 1, null, Now).Value);
        var added = await repository.AddAsync(another);

        duplicate.IsFailure.Should().BeTrue();
        duplicate.Error.Should().Be(MenuItemReview.AlreadyReviewed);
        added.IsSuccess.Should().BeTrue();
        (await IntegrationTestData.ReadReviewsAsync(factory)).Should().BeEquivalentTo([existing, another]);
    }
}
