using System.Net;
using CampusCanteen.Api.Domain.DailyMenus;
using CampusCanteen.Api.Domain.MenuItems;
using CampusCanteen.Api.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace CampusCanteen.Api.Tests.Features;

public class DevelopmentSeedDataTests
{
    [Fact]
    public async Task DevelopmentFixtures_SupportTheDeleteScenarios()
    {
        using var factory = CreateFactory("Development", true);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        var scenarios = new (string Path, HttpStatusCode Expected)[]
        {
            ($"/api/menu-items/{DevelopmentSeedData.MenuItemId}", HttpStatusCode.NoContent),
            ($"/api/menu-items/{Guid.NewGuid()}", HttpStatusCode.NotFound),
            ($"/api/menu-items/{DevelopmentSeedData.ReferencedMenuItemId}", HttpStatusCode.BadRequest),
            ($"/api/daily-menus/{DevelopmentSeedData.DailyMenuId}", HttpStatusCode.NoContent),
            ($"/api/daily-menus/{DevelopmentSeedData.DailyMenuId}", HttpStatusCode.NotFound),
            ("/api/daily-menus/not-a-guid", HttpStatusCode.NotFound)
        };

        foreach (var scenario in scenarios)
        {
            var response = await client.DeleteAsync(scenario.Path);
            Assert.Equal(scenario.Expected, response.StatusCode);
        }

        Assert.Null(factory.Services.GetRequiredService<IDailyMenuRepository>()
            .GetById(DevelopmentSeedData.DailyMenuId));
        Assert.NotNull(factory.Services.GetRequiredService<IMenuItemRepository>()
            .GetById(DevelopmentSeedData.ReferencedMenuItemId));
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

    private static WebApplicationFactory<Program> CreateFactory(string environment, bool seed) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.UseSetting("SeedPostmanData", seed.ToString());
        });
}
