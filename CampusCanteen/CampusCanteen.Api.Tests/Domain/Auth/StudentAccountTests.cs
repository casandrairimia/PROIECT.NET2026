using CampusCanteen.Api.Domain.Auth;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Domain.Auth;

public class StudentAccountTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 23, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Given_EmailAndHash_When_CreatingAccount_Then_IsUnverifiedStudent()
    {
        var account = new StudentAccount("  Ana@student.uaic.ro ", "hash");

        account.Id.Should().NotBeEmpty();
        account.Email.Should().Be("Ana@student.uaic.ro");
        account.NormalizedEmail.Should().Be("ANA@STUDENT.UAIC.RO");
        account.Role.Should().Be(UserRole.Student);
        account.IsEmailVerified.Should().BeFalse();
        account.EmailVerifiedAt.Should().BeNull();
    }

    [Theory]
    [InlineData(UserRole.CanteenAdmin)]
    [InlineData(UserRole.KitchenStaff)]
    public void Given_StaffRole_When_CreatingAccount_Then_KeepsRole(UserRole role)
    {
        var account = new StudentAccount("staff@uaic.ro", "hash", role);

        account.Role.Should().Be(role);
    }

    [Fact]
    public void Given_UnverifiedAccount_When_MarkingEmailVerified_Then_StoresVerificationTime()
    {
        var account = new StudentAccount("ana@student.uaic.ro", "hash");

        account.MarkEmailVerified(Now);

        account.IsEmailVerified.Should().BeTrue();
        account.EmailVerifiedAt.Should().Be(Now);
    }

    [Fact]
    public void Given_VerifiedAccount_When_MarkingEmailVerifiedAgain_Then_KeepsFirstVerificationTime()
    {
        var account = new StudentAccount("ana@student.uaic.ro", "hash");
        account.MarkEmailVerified(Now);

        account.MarkEmailVerified(Now.AddDays(1));

        account.EmailVerifiedAt.Should().Be(Now);
    }

    [Fact]
    public void Given_NewHash_When_ChangingPasswordHash_Then_ReplacesOnlyTheHash()
    {
        var account = new StudentAccount("ana@student.uaic.ro", "old-hash");
        var id = account.Id;

        account.ChangePasswordHash("new-hash");

        account.PasswordHash.Should().Be("new-hash");
        account.Id.Should().Be(id);
        account.Email.Should().Be("ana@student.uaic.ro");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_EmptyHash_When_ChangingPasswordHash_Then_ThrowsAndKeepsOldHash(string? hash)
    {
        var account = new StudentAccount("ana@student.uaic.ro", "old-hash");

        var act = () => account.ChangePasswordHash(hash!);

        act.Should().Throw<ArgumentException>();
        account.PasswordHash.Should().Be("old-hash");
    }
}
