using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Infrastructure.Auth;
using CampusCanteen.Api.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace CampusCanteen.Api.Tests.Infrastructure;

public sealed class KitchenStaffSeederTests
{
    private const string FirstEmail = "bucatar1@gmail.com";
    private const string SecondEmail = "bucatar2@yahoo.com";
    private const string Password = "ParolaBucatar!2026";

    private static readonly PasswordHasher<string> Hasher = new();

    private static KitchenStaffSeeder CreateSeeder(CampusCanteenDbContext db) =>
        new(db, Hasher, TimeProvider.System, NullLogger<KitchenStaffSeeder>.Instance);

    [Fact]
    public async Task Given_NoAccountsConfigured_When_Seeding_Then_CreatesNothing()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();

        var created = await CreateSeeder(db).SeedAsync([]);

        created.Should().Be(0);
        await using var verification = database.CreateContext();
        (await verification.StudentAccounts.AnyAsync()).Should().BeFalse();
    }

    [Fact]
    public async Task Given_ConfiguredAccounts_When_Seeding_Then_CreatesVerifiedKitchenStaffWithHashedPasswords()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();

        var created = await CreateSeeder(db).SeedAsync(
            [new($" {FirstEmail} ", Password), new(SecondEmail, Password)]);

        created.Should().Be(2);
        await using var verification = database.CreateContext();
        var accounts = await verification.StudentAccounts.AsNoTracking().ToListAsync();
        accounts.Select(account => account.Email).Should().BeEquivalentTo([FirstEmail, SecondEmail]);
        accounts.Should().AllSatisfy(account =>
        {
            account.Role.Should().Be(UserRole.KitchenStaff);
            account.IsEmailVerified.Should().BeTrue();
            account.PasswordHash.Should().NotContain(Password);
            Hasher.VerifyHashedPassword(account.Email, account.PasswordHash, Password)
                .Should().NotBe(PasswordVerificationResult.Failed);
        });
    }

    [Fact]
    public async Task Given_SomeAccountsAlreadyExist_When_Seeding_Then_CreatesOnlyMissingAndKeepsExistingUnchanged()
    {
        using var database = new SqliteTestDatabase();
        await using (var seedContext = database.CreateContext())
            (await CreateSeeder(seedContext).SeedAsync([new(FirstEmail, Password)])).Should().Be(1);
        await using var db = database.CreateContext();

        var created = await CreateSeeder(db).SeedAsync(
            [new(FirstEmail.ToUpperInvariant(), "AltaParola!2026"), new(SecondEmail, Password)]);

        created.Should().Be(1);
        await using var verification = database.CreateContext();
        var first = await verification.StudentAccounts.SingleAsync(account => account.Email == FirstEmail);
        Hasher.VerifyHashedPassword(first.Email, first.PasswordHash, Password)
            .Should().NotBe(PasswordVerificationResult.Failed);
        (await verification.StudentAccounts.CountAsync()).Should().Be(2);
    }

    [Fact]
    public async Task Given_EmailOfExistingStudent_When_Seeding_Then_DoesNotPromoteTheStudent()
    {
        using var database = new SqliteTestDatabase();
        await using (var seedContext = database.CreateContext())
        {
            seedContext.StudentAccounts.Add(new StudentAccount(FirstEmail, Hasher.HashPassword(FirstEmail, Password)));
            await seedContext.SaveChangesAsync();
        }
        await using var db = database.CreateContext();

        var created = await CreateSeeder(db).SeedAsync([new(FirstEmail, Password)]);

        created.Should().Be(0);
        await using var verification = database.CreateContext();
        (await verification.StudentAccounts.SingleAsync()).Role.Should().Be(UserRole.Student);
    }

    public static TheoryData<KitchenStaffAccountSettings> InvalidEntries => new()
    {
        new KitchenStaffAccountSettings(FirstEmail, null),
        new KitchenStaffAccountSettings(null, Password),
        new KitchenStaffAccountSettings("nu-este-email", Password),
        new KitchenStaffAccountSettings(FirstEmail, "scurta!A"),
        new KitchenStaffAccountSettings(FirstEmail, "faramajusculasaucaracterspecial")
    };

    [Theory]
    [MemberData(nameof(InvalidEntries))]
    public async Task Given_InvalidEntry_When_Seeding_Then_FailsWithoutCreatingAnyAccount(
        KitchenStaffAccountSettings invalid)
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();

        var seeding = () => CreateSeeder(db).SeedAsync([new(SecondEmail, Password), invalid]);

        await seeding.Should().ThrowAsync<InvalidOperationException>();
        await using var verification = database.CreateContext();
        (await verification.StudentAccounts.AnyAsync()).Should().BeFalse();
    }

    [Fact]
    public async Task Given_SameEmailListedTwice_When_Seeding_Then_FailsWithoutCreatingAnyAccount()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();

        var seeding = () => CreateSeeder(db).SeedAsync(
            [new(FirstEmail, Password), new(FirstEmail.ToUpperInvariant(), Password)]);

        await seeding.Should().ThrowAsync<InvalidOperationException>();
        await using var verification = database.CreateContext();
        (await verification.StudentAccounts.AnyAsync()).Should().BeFalse();
    }
}
