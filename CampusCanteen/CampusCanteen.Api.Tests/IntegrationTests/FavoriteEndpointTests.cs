using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.Favorites;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.IntegrationTests;

public sealed class FavoriteEndpointTests
{
    private const string Path = "/api/v1/student/favorites";

    [Fact]
    public async Task Favorites_ArePrivateAndIdempotent()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var first = factory.CreateClient();
        using var second = factory.CreateClient();
        await IntegrationTestData.SignInStudentAsync(factory, first, "first@student.uaic.ro");
        await IntegrationTestData.SignInStudentAsync(factory, second, "second@student.uaic.ro");
        var dish = await IntegrationTestData.SeedMenuItemAsync(factory);
        var url = $"{Path}/{dish.Id}";

        (await first.PutAsync(url, null)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await first.PutAsync(url, null)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await second.GetFromJsonAsync<FavoriteDish[]>(Path)).Should().BeEmpty();
        (await second.DeleteAsync(url)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await first.GetFromJsonAsync<FavoriteDish[]>(Path)).Should().Equal(new FavoriteDish(dish.Id, dish.Title));
        (await first.DeleteAsync(url)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await first.GetFromJsonAsync<FavoriteDish[]>(Path)).Should().BeEmpty();
        (await first.PutAsync($"{Path}/{Guid.NewGuid()}", null)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Favorites_RequireAuthentication()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        var url = $"{Path}/{Guid.NewGuid()}";
        (await client.GetAsync(Path)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await client.PutAsync(url, null)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await client.DeleteAsync(url)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
