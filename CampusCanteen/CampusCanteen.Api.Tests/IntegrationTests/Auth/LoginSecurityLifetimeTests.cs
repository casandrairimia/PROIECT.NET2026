using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;

namespace CampusCanteen.Api.Tests.IntegrationTests.Auth;

public sealed class LoginSecurityLifetimeTests
{
    [Fact]
    public void GivenTwoScopes_WhenResolvingLoginSecurity_ThenReusesTheUnknownAccountHashOwner()
    {
        using var factory = new SqliteWebApplicationFactory();

        var firstSecurity = factory.CreateScopedService<IStudentLoginSecurity>();
        var secondSecurity = factory.CreateScopedService<IStudentLoginSecurity>();
        var firstHasher = factory.CreateScopedService<IPasswordHasher<string>>();
        var secondHasher = factory.CreateScopedService<IPasswordHasher<string>>();

        firstSecurity.Should().BeSameAs(secondSecurity);
        firstHasher.Should().BeSameAs(secondHasher);
    }
}
