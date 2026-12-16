using System.Net;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.IntegrationTests;

public sealed class ApiErrorResponseTests
{
    [Theory]
    [InlineData("/api/route-that-does-not-exist")]
    [InlineData("/weatherforecast")]
    public async Task Given_UnknownRoute_When_Requested_Then_ReturnsProblemDetails(string path)
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(path);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("\"status\":404");
        body.Should().Contain("\"title\"");
    }
}
