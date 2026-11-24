using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Auth;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Domain.Auth;

public class OtpChallengeTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 23, 8, 0, 0, TimeSpan.Zero);
    private static readonly Guid AccountId = Guid.NewGuid();

    [Theory]
    [InlineData(OtpPurpose.Login, 5)]
    [InlineData(OtpPurpose.EmailVerification, 15)]
    public void Given_Purpose_When_CreatingChallenge_Then_SetsStateAndLifetime(OtpPurpose purpose, int minutes)
    {
        var challenge = OtpChallenge.Create(AccountId, purpose, "hash", Now);

        challenge.Id.Should().NotBeEmpty();
        challenge.AccountId.Should().Be(AccountId);
        challenge.Purpose.Should().Be(purpose);
        challenge.CodeHash.Should().Be("hash");
        challenge.CreatedAt.Should().Be(Now);
        challenge.ExpiresAt.Should().Be(Now.AddMinutes(minutes));
        challenge.Attempts.Should().Be(0);
        challenge.IsConsumed.Should().BeFalse();
    }

    [Fact]
    public void Given_EmptyAccountId_When_CreatingChallenge_Then_Throws()
    {
        var create = () => OtpChallenge.Create(Guid.Empty, OtpPurpose.Login, "hash", Now);

        create.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_BlankHash_When_CreatingChallenge_Then_Throws(string codeHash)
    {
        var create = () => OtpChallenge.Create(AccountId, OtpPurpose.Login, codeHash, Now);

        create.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Given_MatchingCodeBeforeExpiry_When_Verifying_Then_SucceedsAndConsumesChallenge()
    {
        var challenge = CreateLoginChallenge();
        var verifiedAt = Now.AddMinutes(5).AddTicks(-1);

        var result = challenge.Verify(codeMatches: true, verifiedAt);

        result.IsSuccess.Should().BeTrue();
        challenge.ConsumedAt.Should().Be(verifiedAt);
        challenge.IsConsumed.Should().BeTrue();
        challenge.Attempts.Should().Be(0);
    }

    [Fact]
    public void Given_WrongCode_When_Verifying_Then_ReturnsInvalidCodeAndCountsAttempt()
    {
        var challenge = CreateLoginChallenge();

        var result = challenge.Verify(codeMatches: false, Now);

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Unauthorized);
        result.Error.Code.Should().Be("Otp.InvalidCode");
        challenge.Attempts.Should().Be(1);
        challenge.IsConsumed.Should().BeFalse();
    }

    [Fact]
    public void Given_ConsumedChallenge_When_Verifying_Then_ReturnsAlreadyUsed()
    {
        var challenge = CreateLoginChallenge();
        challenge.Verify(codeMatches: true, Now);

        var result = challenge.Verify(codeMatches: true, Now.AddSeconds(1));

        result.Error.Code.Should().Be("Otp.AlreadyUsed");
        challenge.ConsumedAt.Should().Be(Now);
    }

    [Fact]
    public void Given_ExpiryMoment_When_Verifying_Then_ReturnsExpiredWithoutCountingAttempt()
    {
        var challenge = CreateLoginChallenge();

        var result = challenge.Verify(codeMatches: true, challenge.ExpiresAt);

        result.Error.Type.Should().Be(ErrorType.Unauthorized);
        result.Error.Code.Should().Be("Otp.Expired");
        challenge.Attempts.Should().Be(0);
        challenge.IsConsumed.Should().BeFalse();
    }

    [Fact]
    public void Given_FourWrongAttempts_When_VerifyingMatchingCode_Then_Succeeds()
    {
        var challenge = CreateLoginChallenge();
        FailAttempts(challenge, OtpChallenge.MaxAttempts - 1);

        var result = challenge.Verify(codeMatches: true, Now);

        result.IsSuccess.Should().BeTrue();
        challenge.Attempts.Should().Be(OtpChallenge.MaxAttempts - 1);
    }

    [Fact]
    public void Given_MaxWrongAttempts_When_VerifyingMatchingCode_Then_ReturnsTooManyAttempts()
    {
        var challenge = CreateLoginChallenge();
        FailAttempts(challenge, OtpChallenge.MaxAttempts);

        var result = challenge.Verify(codeMatches: true, Now);

        result.Error.Type.Should().Be(ErrorType.Unauthorized);
        result.Error.Code.Should().Be("Otp.TooManyAttempts");
        challenge.Attempts.Should().Be(OtpChallenge.MaxAttempts);
        challenge.IsConsumed.Should().BeFalse();
    }

    [Theory]
    [InlineData(59, false)]
    [InlineData(60, true)]
    public void Given_ElapsedSeconds_When_CheckingResend_Then_AppliesCooldown(int seconds, bool expected)
    {
        var challenge = CreateLoginChallenge();

        var canResend = challenge.CanResend(Now.AddSeconds(seconds));

        canResend.Should().Be(expected);
    }

    [Fact]
    public void Given_ConsumedChallenge_When_CheckingResend_Then_ReturnsFalse()
    {
        var challenge = CreateLoginChallenge();
        challenge.Verify(codeMatches: true, Now);

        var canResend = challenge.CanResend(Now.AddMinutes(2));

        canResend.Should().BeFalse();
    }

    [Fact]
    public void Given_ActiveChallenge_When_Revoking_Then_CodeCanNoLongerBeUsed()
    {
        var challenge = CreateLoginChallenge();
        var revokedAt = Now.AddMinutes(1);

        challenge.Revoke(revokedAt);

        challenge.ConsumedAt.Should().Be(revokedAt);
        challenge.Verify(codeMatches: true, revokedAt).Error.Code.Should().Be("Otp.AlreadyUsed");
    }

    [Fact]
    public void Given_RevokedChallenge_When_RevokingAgain_Then_KeepsFirstRevocationTime()
    {
        var challenge = CreateLoginChallenge();
        challenge.Revoke(Now);

        challenge.Revoke(Now.AddMinutes(1));

        challenge.ConsumedAt.Should().Be(Now);
    }

    private static OtpChallenge CreateLoginChallenge() =>
        OtpChallenge.Create(AccountId, OtpPurpose.Login, "hash", Now);

    private static void FailAttempts(OtpChallenge challenge, int count)
    {
        for (var attempt = 0; attempt < count; attempt++)
            challenge.Verify(codeMatches: false, Now);
    }
}
