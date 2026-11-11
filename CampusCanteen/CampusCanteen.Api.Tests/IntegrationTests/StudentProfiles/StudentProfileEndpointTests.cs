using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using CampusCanteen.Api.Features.Auth.Login;
using CampusCanteen.Api.Features.Auth.Register;
using CampusCanteen.Api.Domain.StudentProfiles;
using CampusCanteen.Api.Features.StudentProfiles;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CampusCanteen.Api.Tests.IntegrationTests.StudentProfiles;

public sealed class StudentProfileEndpointTests
{
    private const string ProfilePath = "/api/v1/student/profile";
    private const string Email = "profile-test@student.uaic.ro";
    private static readonly StudentProfileRequest InitialProfile =
        new("  Ana Popescu  ", "  0712345678  ", Vegetarian: true, Allergens: [" Lapte ", "lapte", "Ouă"]);

    [Fact]
    public async Task Given_AuthenticatedStudent_When_CreatingReadingAndEditing_Then_PersistsOwnProfile()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var studentId = await SignInAsync(client, Email);
        var edited = new StudentProfileRequest(
            "Ana Ionescu", "  ", GlutenFree: true, LactoseFree: true, OrderNotifications: false, Allergens: []);

        using var created = await client.PostAsJsonAsync(ProfilePath, InitialProfile);
        using var read = await client.GetAsync(ProfilePath);
        using var updated = await client.PutAsJsonAsync(ProfilePath, new
        {
            edited.FullName, edited.Phone, edited.Vegetarian, edited.GlutenFree,
            edited.LactoseFree, edited.OrderNotifications, edited.Allergens, email = "different@student.uaic.ro"
        });

        created.StatusCode.Should().Be(HttpStatusCode.Created);
        created.Headers.Location!.OriginalString.Should().Be(ProfilePath);
        read.StatusCode.Should().Be(HttpStatusCode.OK);
        (await read.Content.ReadFromJsonAsync<StudentProfileResponse>()).Should().BeEquivalentTo(
            new StudentProfileResponse("Ana Popescu", "0712345678", true, false, false, true, Email, ["Lapte", "Ouă"]));
        updated.StatusCode.Should().Be(HttpStatusCode.OK);
        var expected = new StudentProfileResponse("Ana Ionescu", null, false, true, true, false, Email, []);
        (await updated.Content.ReadFromJsonAsync<StudentProfileResponse>()).Should().BeEquivalentTo(expected);
        var stored = (await ReadProfilesAsync(factory)).Should().ContainSingle().Which;
        stored.StudentId.Should().Be(studentId);
        stored.Version.Should().Be(1);
        StudentProfileResponse.From(stored, Email).Should().BeEquivalentTo(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("invalid-token")]
    public async Task Given_MissingOrInvalidIdentity_When_AccessingProfile_Then_ReturnsUnauthorized(string? token)
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        if (token is not null)
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var get = await client.GetAsync(ProfilePath);
        using var post = await client.PostAsJsonAsync(ProfilePath, InitialProfile);
        using var put = await client.PutAsJsonAsync(ProfilePath, InitialProfile);

        get.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        post.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        put.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await ReadProfilesAsync(factory)).Should().BeEmpty();
    }

    [Fact]
    public async Task Given_StudentWithoutProfile_When_SupplyingAnotherStudentId_Then_CannotAccessTheirProfile()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var owner = factory.CreateClient();
        using var other = factory.CreateClient();
        var ownerId = await SignInAsync(owner, Email);
        await SignInAsync(other, "other-profile-test@student.uaic.ro");
        using var created = await owner.PostAsJsonAsync(ProfilePath, InitialProfile);
        created.StatusCode.Should().Be(HttpStatusCode.Created);

        using var read = await other.GetAsync($"{ProfilePath}?studentId={ownerId}");
        using var edit = await other.PutAsJsonAsync(ProfilePath, new { studentId = ownerId, fullName = "Another name" });

        read.StatusCode.Should().Be(HttpStatusCode.NotFound);
        edit.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var stored = (await ReadProfilesAsync(factory)).Should().ContainSingle().Which;
        stored.StudentId.Should().Be(ownerId);
        stored.FullName.Should().Be("Ana Popescu");
        stored.Version.Should().Be(0);
    }

    [Fact]
    public async Task Given_ExistingProfile_When_CreatingAgain_Then_ReturnsConflictAndKeepsOriginal()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        await SignInAsync(client, Email);
        using var created = await client.PostAsJsonAsync(ProfilePath, InitialProfile);
        created.StatusCode.Should().Be(HttpStatusCode.Created);

        using var duplicate = await client.PostAsJsonAsync(ProfilePath, new StudentProfileRequest("New name"));

        duplicate.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var stored = (await ReadProfilesAsync(factory)).Should().ContainSingle().Which;
        stored.FullName.Should().Be("Ana Popescu");
        stored.Version.Should().Be(0);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task Given_InvalidName_When_CreatingOrEditing_Then_ReturnsBadRequestWithoutChangingProfile(string? name)
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        await SignInAsync(client, Email);
        var invalid = new StudentProfileRequest(name);
        using var invalidCreate = await client.PostAsJsonAsync(ProfilePath, invalid);
        using var created = await client.PostAsJsonAsync(ProfilePath, InitialProfile);
        created.StatusCode.Should().Be(HttpStatusCode.Created);

        using var invalidEdit = await client.PutAsJsonAsync(ProfilePath, invalid);

        invalidCreate.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        invalidEdit.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var stored = (await ReadProfilesAsync(factory)).Should().ContainSingle().Which;
        stored.FullName.Should().Be("Ana Popescu");
        stored.Vegetarian.Should().BeTrue();
        stored.Version.Should().Be(0);
    }

    private static async Task<Guid> SignInAsync(HttpClient client, string email)
    {
        var credentials = new { email, password = "Test-only-password-123!" };
        using var registered = await client.PostAsJsonAsync("/api/v1/auth/register", credentials);
        registered.StatusCode.Should().Be(HttpStatusCode.Created);
        var account = await registered.Content.ReadFromJsonAsync<RegisterResponse>();

        using var loggedIn = await client.PostAsJsonAsync("/api/v1/auth/login", credentials);
        loggedIn.StatusCode.Should().Be(HttpStatusCode.OK);
        var login = await loggedIn.Content.ReadFromJsonAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.AccessToken);
        return account!.StudentId;
    }

    private static async Task<List<StudentProfile>> ReadProfilesAsync(
        WebApplicationFactory<Program> factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusCanteenDbContext>();
        return await db.StudentProfiles.AsNoTracking().ToListAsync();
    }
}
