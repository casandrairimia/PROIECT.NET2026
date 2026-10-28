---
name: integration-testing
description: Generate and update API integration tests using WebApplicationFactory and a real SQLite in-memory database. Use after the API slices and EF Core SQLite repositories are implemented.
---

# Integration testing

## Before writing tests
- Inspect the API project, its routes, request and response types, DbContext, and repository registrations.
- Use the existing interfaces and production configuration. Do not change handlers or slices to make tests easier.
- If EF Core SQLite persistence is not present, stop and report what is missing. Do not use the in-memory repositories as a substitute.

## Test setup
- Use xUnit and `WebApplicationFactory<Program>`.
- Send real HTTP requests through the test server.
- Use SQLite in-memory with one connection kept open for the entire test.
- Give each test a fresh database and dispose the connection and factory after the test.
- Configure the test host to use the isolated database through the existing `SqliteWebApplicationFactory`. Do not add competing DbContext registrations or change production code for test setup.
- Use FluentAssertions 7.*. If that version is not referenced, report the missing package; do not silently use another major version.

## Test cases
- For every API slice, generate at least one successful case and one expected failure.
- Every test must assert the HTTP status, response body, and resulting database state.
- For failures, assert that the database was not changed.
- Use `Given_<state>_When_<action>_Then_<expected>` names.
- Keep tests independent and use Arrange–Act–Assert with blank lines between sections.
- Do not use mocks, shared databases, test-order dependencies, or direct handler calls.

## Example shape
`Given_ValidRequest_When_CreatingMenu_Then_ReturnsCreatedAndPersistsMenu`
Arrange: create the test client and request.
Act: send the HTTP request.
Assert: check the status and response, then query SQLite and check the stored menu.

## Coverage and contract preservation
- Generate tests for every existing use case: Create, Update, Delete, GetById and GetAll, where available.
- Preserve each endpoint's existing route, HTTP status, JSON shape, error body and Location header.
- For every failure, assert that the database remains unchanged.
- For every query, assert that the database remains unchanged.

## Isolation and database assertions

- For HTTP integration tests, inspect and reuse `SqliteWebApplicationFactory`. Give each test its own factory and isolated SQLite in-memory database, and keep the factory's keep-alive connection open until the test ends. Do not require a specific connection string if the existing factory meets these isolation requirements.
- Use `SqliteTestDatabase` only where it fits the test; do not assume it configures the HTTP test host.
- Keep the connection open until the HTTP request and database assertions are complete.
- Initialize the fresh database schema before sending the request.
- After the HTTP call, use a fresh service scope and `CampusCanteenDbContext` to verify persisted state.
- Dispose the factory and its SQLite connection after the test ends.
- Do not share databases or fixtures that share a database between tests.

## Output example
Generate a complete xUnit integration test using the project's actual route, request and response types, test factory and DbContext. Follow this shape:

```csharp
[Fact]
public async Task Given_ValidRequest_When_CreatingMenu_Then_ReturnsCreatedAndPersistsMenu()
{
    using var factory = new SqliteWebApplicationFactory();
    using var client = factory.CreateClient();
    var request = new CreateDailyMenuRequest(
        new DateOnly(2026, 10, 29),
        new TimeOnly(10, 0));
    
    using var response = await client.PostAsJsonAsync("/api/daily-menus", request);
    
    response.StatusCode.Should().Be(HttpStatusCode.Created);

    var body = await response.Content.ReadFromJsonAsync<CreateDailyMenuResponse>();
    body.Should().NotBeNull();

    var createdMenu = body!;
    createdMenu.Date.Should().Be(request.Date);
    createdMenu.OrderCutoff.Should().Be(request.OrderCutoff);
    createdMenu.IsPublished.Should().BeFalse();

    response.Headers.Location!.PathAndQuery
        .Should().Be($"/api/daily-menus/{createdMenu.Id}");

    var db = factory.CreateScopedService<CampusCanteenDbContext>();
    var savedMenu = await db.Set<DailyMenu>()
        .SingleAsync(menu => menu.Id == createdMenu.Id);

    savedMenu.Date.Should().Be(request.Date);
    savedMenu.OrderCutoff.Should().Be(request.OrderCutoff);
}
```
Use CampusCanteenDbContext, the DbContext defined by the efcore-sqlite-repositories skill. Before generating tests, inspect SqliteWebApplicationFactory and SqliteTestDatabase and reuse their setup when it meets the isolation requirements below.
The generated test must also include the complete setup for its factory, client, SQLite connection and schema initialization, using the actual APIs found in the project.