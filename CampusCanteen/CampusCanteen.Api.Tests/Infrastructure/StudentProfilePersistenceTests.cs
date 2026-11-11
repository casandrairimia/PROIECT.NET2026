using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.StudentProfiles;
using CampusCanteen.Api.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Api.Tests.Infrastructure;

public sealed class StudentProfilePersistenceTests
{
    [Fact]
    public async Task Given_TwoEditsOfSameVersion_When_SavingStaleEdit_Then_KeepsTheFirstEdit()
    {
        using var database = new SqliteTestDatabase();
        var studentId = Guid.NewGuid();
        var data = new StudentProfileData("Ana Popescu", null, false, false, false, true);
        await using var seedContext = database.CreateContext();
        var seedRepository = new EfStudentProfileRepository(seedContext);
        (await seedRepository.AddAsync(StudentProfile.Create(studentId, data).Value)).IsSuccess.Should().BeTrue();

        await using var firstContext = database.CreateContext();
        await using var staleContext = database.CreateContext();
        var firstRepository = new EfStudentProfileRepository(firstContext);
        var staleRepository = new EfStudentProfileRepository(staleContext);
        var first = (await firstRepository.GetForUpdateAsync(studentId))!;
        var stale = (await staleRepository.GetForUpdateAsync(studentId))!;
        _ = first.Update(data with { Vegetarian = true }).Value;
        _ = stale.Update(data with { GlutenFree = true }).Value;
        (await firstRepository.UpdateAsync(first)).IsSuccess.Should().BeTrue();

        var result = await staleRepository.UpdateAsync(stale);

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("StudentProfile.ConcurrencyConflict");
        staleContext.Entry(stale).State.Should().Be(EntityState.Detached);
        await using var verificationContext = database.CreateContext();
        var saved = (await new EfStudentProfileRepository(verificationContext).GetAsync(studentId))!;
        saved.Vegetarian.Should().BeTrue();
        saved.GlutenFree.Should().BeFalse();
        saved.Version.Should().Be(1);
    }
}
