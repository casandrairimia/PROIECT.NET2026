using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace CampusCanteen.Api.Tests.Features;

public class PostmanCollectionTests
{
    [Fact]
    public async Task Collection_AllSixRequestsWorkWithOptInDevelopmentFixtures()
    {
        using var factory = CreateFactory("Development");
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
        using var document = JsonDocument.Parse(File.ReadAllText(FindCollection()));
        var root = document.RootElement;
        var variables = root.GetProperty("variable").EnumerateArray().ToDictionary(
            item => item.GetProperty("key").GetString()!, item => item.GetProperty("value").GetString()!);
        var count = 0;

        foreach (var folder in root.GetProperty("item").EnumerateArray())
        {
            Assert.Equal(3, folder.GetProperty("item").GetArrayLength());
            foreach (var item in folder.GetProperty("item").EnumerateArray())
            {
                var request = item.GetProperty("request");
                var url = request.GetProperty("url").GetString()!.Replace("{{baseUrl}}", "");
                foreach (var variable in variables)
                    url = url.Replace("{{" + variable.Key + "}}", variable.Value);

                var testScript = string.Join("\n", item.GetProperty("event")[0]
                    .GetProperty("script").GetProperty("exec").EnumerateArray().Select(line => line.GetString()));
                var match = Regex.Match(testScript, @"status\((\d+)\)");
                Assert.True(match.Success, "Each request must assert its HTTP status.");
                var expected = (HttpStatusCode)int.Parse(match.Groups[1].Value);

                var response = await client.SendAsync(new HttpRequestMessage(
                    new HttpMethod(request.GetProperty("method").GetString()!), url));

                Assert.Equal(expected, response.StatusCode);
                if (expected == HttpStatusCode.NoContent)
                    Assert.Empty(await response.Content.ReadAsStringAsync());
                if (expected == HttpStatusCode.BadRequest)
                {
                    Assert.Contains("referenced", await response.Content.ReadAsStringAsync());
                    Assert.NotNull(factory.Services.GetRequiredService<IMenuItemRepository>()
                        .GetById(DevelopmentSeedData.ReferencedMenuItemId));
                }

                count++;
            }
        }

        Assert.Equal(6, count);
        Assert.Null(factory.Services.GetRequiredService<IDailyMenuRepository>().GetById(DevelopmentSeedData.DailyMenuId));
        Assert.NotNull(factory.Services.GetRequiredService<IMenuItemRepository>().GetById(DevelopmentSeedData.ReferencedMenuItemId));
    }

    [Theory]
    [InlineData("Production", true)]
    [InlineData("Development", false)]
    public void Fixtures_AreAbsentOutsideExplicitDevelopmentOptIn(string environment, bool seed)
    {
        using var factory = CreateFactory(environment, seed);

        Assert.Empty(factory.Services.GetRequiredService<IMenuItemRepository>().GetAll());
        Assert.Empty(factory.Services.GetRequiredService<IDailyMenuRepository>().GetAll());
    }

    private static WebApplicationFactory<Program> CreateFactory(string environment, bool seed = true) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.UseSetting("SeedPostmanData", seed.ToString());
        });

    private static string FindCollection()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            var path = Path.Combine(directory.FullName, "postman", "Person5.postman_collection.json");
            if (File.Exists(path))
                return path;
        }

        throw new FileNotFoundException("Person 5 Postman collection was not found in the repository.");
    }
}
