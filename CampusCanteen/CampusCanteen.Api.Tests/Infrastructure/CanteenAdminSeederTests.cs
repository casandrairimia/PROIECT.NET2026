using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Infrastructure.Auth;
using CampusCanteen.Api.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace CampusCanteen.Api.Tests.Infrastructure;

public sealed class CanteenAdminSeederTests
{
    private const string Email = "admin@campus.ro";
    private const string Password = "ParolaAdmin!2026";

    private static readonly PasswordHasher<string> Hasher = new();

    private static CanteenAdminSeeder CreateSeeder(CampusCanteenDbContext db) =>
        new(db, Hasher, TimeProvider.System, NullLogger<CanteenAdminSeeder>.Instance);

    [Fact]
    public async Task Given_NoAdminConfigured_When_Seeding_Then_CreatesNothing()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();

        var outcome = await CreateSeeder(db).SeedAsync(null, null);

        outcome.Should().Be(CanteenAdminSeedOutcome.NotConfigured);
        await using var verification = database.CreateContext();
        (await verification.StudentAccounts.AnyAsync()).Should().BeFalse();
    }

    [Fact]
    public async Task Given_ConfiguredAdmin_When_Seeding_Then_CreatesVerifiedAdminWithHashedPassword()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();

        var outcome = await CreateSeeder(db).SeedAsync($"  {Email} ", Password);

        outcome.Should().Be(CanteenAdminSeedOutcome.Created);
        await using var verification = database.CreateContext();
        var admin = await verification.StudentAccounts.SingleAsync();
        admin.Email.Should().Be(Email);
        admin.Role.Should().Be(UserRole.CanteenAdmin);
        admin.IsEmailVerified.Should().BeTrue();
        admin.PasswordHash.Should().NotContain(Password);
        Hasher.VerifyHashedPassword(admin.Email, admin.PasswordHash, Password)
            .Should().NotBe(PasswordVerificationResult.Failed);
    }

    [Fact]
    public async Task Given_ExistingAdmin_When_Seeding_Then_DoesNotCreateAnotherOrChangeIt()
    {
        using var database = new SqliteTestDatabase();
        await using (var seedContext = database.CreateContext())
            (await CreateSeeder(seedContext).SeedAsync(Email, Password)).Should().Be(CanteenAdminSeedOutcome.Created);
        await using var db = database.CreateContext();

        var outcome = await CreateSeeder(db).SeedAsync("alt.admin@campus.ro", "AltaParola!2026");

        outcome.Should().Be(CanteenAdminSeedOutcome.AdminAlreadyExists);
        await using var verification = database.CreateContext();
        var admin = await verification.StudentAccounts.SingleAsync();
        admin.Email.Should().Be(Email);
        Hasher.VerifyHashedPassword(admin.Email, admin.PasswordHash, Password)
            .Should().NotBe(PasswordVerificationResult.Failed);
    }

    [Fact]
    public async Task Given_EmailOfExistingStudent_When_Seeding_Then_DoesNotPromoteTheStudent()
    {
        using var database = new SqliteTestDatabase();
        await using (var seedContext = database.CreateContext())
        {
            seedContext.StudentAccounts.Add(new StudentAccount(Email, Hasher.HashPassword(Email, Password)));
            await seedContext.SaveChangesAsync();
        }
        await using var db = database.CreateContext();

        var outcome = await CreateSeeder(db).SeedAsync(Email.ToUpperInvariant(), Password);

        outcome.Should().Be(CanteenAdminSeedOutcome.EmailTakenByOtherAccount);
        await using var verification = database.CreateContext();
        var account = await verification.StudentAccounts.SingleAsync();
        account.Role.Should().Be(UserRole.Student);
    }

    [Theory]
    [InlineData(Email, null)]
    [InlineData(null, Password)]
    [InlineData("nu-este-email", Password)]
    [InlineData(Email, "scurta!A")]
    [InlineData(Email, "faramajusculasaucaracterspecial")]
    public async Task Given_InvalidConfiguration_When_Seeding_Then_FailsWithoutCreatingAccount(
        string? email, string? password)
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();

        var seeding = () => CreateSeeder(db).SeedAsync(email, password);

        await seeding.Should().ThrowAsync<InvalidOperationException>();
        await using var verification = database.CreateContext();
        (await verification.StudentAccounts.AnyAsync()).Should().BeFalse();
    }
}
