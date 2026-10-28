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
- Replace only the production database registration needed to point the app to that test database.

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
- Each test must own its SQLite connection, database and WebApplicationFactory instance.
- Keep that test's SQLite connection open until the test ends; dispose the factory and connection afterward.
- Initialize the schema for the fresh database before sending the request.
- After the HTTP request, create a service scope and inspect the actual test DbContext to verify persisted state.
- Do not share fixtures that share a database between tests.

## Output example
Generate a complete xUnit integration test using the project's actual route, request and response types, test factory and DbContext. Follow this shape:

```csharp
[Fact]
public async Task Given_ValidRequest_When_CreatingMenu_Then_ReturnsCreatedAndPersistsMenu()
{
    var request = new CreateDailyMenuRequest(
    new DateOnly(2026, 10, 29),
    new TimeOnly(10, 0));

    using var response = await client.PostAsJsonAsync("/api/daily-menus", request);
response.StatusCode.Should().Be(HttpStatusCode.Created);

var body = await response.Content.ReadFromJsonAsync<CreateDailyMenuResponse>();
body.Should().NotBeNull();
body!.Date.Should().Be(request.Date);
body.OrderCutoff.Should().Be(request.OrderCutoff);
body.IsPublished.Should().BeFalse();
response.Headers.Location!.PathAndQuery
    .Should().Be($"/api/daily-menus/{body.Id}");

using var scope = factory.Services.CreateScope();
var db = scope.ServiceProvider.GetRequiredService<ActualDbContext>();
var savedMenu = await db.Set<DailyMenu>()
    .SingleAsync(menu => menu.Id == body.Id);

savedMenu.Date.Should().Be(request.Date);
savedMenu.OrderCutoff.Should().Be(request.OrderCutoff);
}
```
ActualDbContext is a placeholder. Replace it with the actual DbContext type from the project. The generated test must include the complete setup for its isolated factory and client.