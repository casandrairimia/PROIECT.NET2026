using System.Net;
using System.Net.Http.Json;
using CampusCanteen.Api.Domain.Auth;
using CampusCanteen.Api.Features.Reports.GetDailyReport;
using CampusCanteen.Api.Infrastructure.Persistence;
using CampusCanteen.Api.Tests.Infrastructure;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.IntegrationTests.Reports;

public sealed class GetSyntheticDailyReportEndpointTests
{
    private const string BaseUrl =
        "/api/v1/reports/daily" +
        "?from=2026-11-16&to=2026-11-20";

    [Fact]
    public async Task SyntheticSource_ReturnsOnlySelectedScenario()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);

        var itemId = Guid.NewGuid();

        var db = factory
            .CreateScopedService<CampusCanteenDbContext>();

        db.SyntheticDemandObservations.AddRange(
            new SyntheticDemandObservation(
                "realistic",
                new DateOnly(2026, 11, 16),
                itemId,
                "[DEMO] Pasta",
                42,
                123),

            new SyntheticDemandObservation(
                "noise",
                new DateOnly(2026, 11, 16),
                itemId,
                "[DEMO] Pasta",
                95,
                456)
        );

        await db.SaveChangesAsync();

        using var response = await client.GetAsync(
            BaseUrl + "&source=synthetic&scenario=realistic");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var report = await response.Content
            .ReadFromJsonAsync<GetDailyReportResponse>();

        report.Should().NotBeNull();
        report!.Source.Should().Be("synthetic");
        report.Scenario.Should().Be("realistic");

        report.Items.Should().ContainSingle();

        report.Items[0].PortionsSold.Should().Be(42);
        report.Items[0].IsSynthetic.Should().BeTrue();
    }

    [Fact]
    public async Task SyntheticSource_CanFilterByMenuItem()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);

        var pastaId = Guid.NewGuid();
        var soupId = Guid.NewGuid();

        var db = factory
            .CreateScopedService<CampusCanteenDbContext>();

        db.SyntheticDemandObservations.AddRange(
            new SyntheticDemandObservation(
                "realistic",
                new DateOnly(2026, 11, 16),
                pastaId,
                "[DEMO] Pasta",
                40,
                123),

            new SyntheticDemandObservation(
                "realistic",
                new DateOnly(2026, 11, 16),
                soupId,
                "[DEMO] Soup",
                20,
                123)
        );

        await db.SaveChangesAsync();

        using var response = await client.GetAsync(
            BaseUrl +
            "&source=synthetic" +
            "&scenario=realistic" +
            $"&menuItemId={pastaId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var report = await response.Content
            .ReadFromJsonAsync<GetDailyReportResponse>();

        report.Should().NotBeNull();

        report!.Items.Should()
            .ContainSingle()
            .Which.MenuItemId.Should().Be(pastaId);
    }

    [Fact]
    public async Task SyntheticSource_PreservesZeroDemand()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);

        var db = factory
            .CreateScopedService<CampusCanteenDbContext>();

        db.SyntheticDemandObservations.Add(
            new SyntheticDemandObservation(
                "realistic",
                new DateOnly(2026, 11, 16),
                Guid.NewGuid(),
                "[DEMO] Soup",
                0,
                123)
        );

        await db.SaveChangesAsync();

        using var response = await client.GetAsync(
            BaseUrl + "&source=synthetic&scenario=realistic");

        var report = await response.Content
            .ReadFromJsonAsync<GetDailyReportResponse>();

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        report.Should().NotBeNull();

        report!.Items.Should()
            .ContainSingle()
            .Which.PortionsSold.Should().Be(0);
    }

    [Fact]
    public async Task RealSource_DoesNotReturnSyntheticObservations()
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);

        var db = factory
            .CreateScopedService<CampusCanteenDbContext>();

        db.SyntheticDemandObservations.Add(
            new SyntheticDemandObservation(
                "realistic",
                new DateOnly(2026, 11, 16),
                Guid.NewGuid(),
                "[DEMO] Pasta",
                50,
                123)
        );

        await db.SaveChangesAsync();

        // No source parameter means real data.

        using var response = await client.GetAsync(BaseUrl);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var report = await response.Content
            .ReadFromJsonAsync<GetDailyReportResponse>();

        report.Should().NotBeNull();
        report!.Source.Should().Be("real");
        report.Items.Should().BeEmpty();
    }

    [Theory]
    [InlineData("&source=synthetic")]
    [InlineData("&source=invalid")]
    [InlineData("&source=synthetic&scenario=unknown")]
    [InlineData("&source=real&scenario=realistic")]
    public async Task InvalidSourceOrScenario_ReturnsBadRequest(
        string queryString)
    {
        using var factory = new SqliteWebApplicationFactory();
        using var client = factory.CreateClient();
        IntegrationTestData.AuthenticateAs(factory, client, UserRole.KitchenStaff);

        using var response = await client.GetAsync(
            BaseUrl + queryString);

        response.StatusCode.Should()
            .Be(HttpStatusCode.BadRequest);
    }
}
