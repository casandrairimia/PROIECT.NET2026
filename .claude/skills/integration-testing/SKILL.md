---
name: integration-testing
description: Generate and update API integration tests using WebApplicationFactory and a real SQLite in-memory database. Use after the API slices, EF Core SQLite repositories and unit tests are implemented.
---

# Integration testing

## Before writing tests
- Inspect the API project, its routes, request and response types, endpoint result types, `ResultHttpMapper`, DbContext and repository registrations.
- Use the existing interfaces and production configuration. Do not change production code, handlers or slices to make tests easier.
- If EF Core SQLite persistence is not present, stop and report what is missing. Do not use the in-memory repositories as a substitute.
- Use FluentAssertions 7.*. If that version is not referenced, report the missing package; do not silently use another major version.

## Layout and names
- Put integration tests under `CampusCanteen.Api.Tests/IntegrationTests/<Feature>/`, one class per use case:
  `IntegrationTests/MenuItems/CreateMenuItemEndpointTests.cs`, namespace
  `CampusCanteen.Api.Tests.IntegrationTests.MenuItems`. Do not place them under `Features/`,
  which mirrors production for unit tests and is used by the unit-test coverage filter.
- Name classes `<UseCase>EndpointTests` and methods `Given_<State>_When_<Action>_Then_<Expected>`.
- Shared seed/read helpers go in one `IntegrationTests/IntegrationTestData.cs`. Keep them small; no
  assertions or business logic in helpers.
- Existing endpoint tests outside `IntegrationTests/` (for example `Features/*EndpointsTests.cs`) belong
  to other skills. Do not modify or delete them; list the ones that do not follow these rules in the report.
- Only exception: a legacy HTTP test that fails solely because it asserts a status or body that the current
  `ResultHttpMapper` contract intentionally changed (for example Conflict 400 -> 409, documented in the
  `cqrs` skill). Update only that method: the failing status/body assertion and the status in its name
  (`ThenReturns400...` -> `ThenReturns409...`). Keep its style, helpers and other assertions; do not touch
  other methods in the file, do not migrate or delete it. Name the changed method in the report.

## Test setup and isolation
- Use xUnit and the existing `SqliteWebApplicationFactory` (a `WebApplicationFactory<Program>`). Each test
  creates its own factory with `using var factory = new SqliteWebApplicationFactory();`. The factory owns a
  uniquely named in-memory SQLite database and a keep-alive connection that stays open until the factory
  is disposed at the end of the test, so every test gets a fresh database.
- Call `factory.CreateClient()` first in Arrange. Starting the host runs `InitializeDatabaseAsync`, which
  creates the schema before any seed data or request. Do not create the schema again or open another
  connection in the test.
- Do not add competing DbContext registrations, static/shared databases, class fixtures that share a
  database, mocks, test-order dependencies, or direct endpoint/handler calls.
- `SqliteTestDatabase` is for repository tests; it does not configure the HTTP host.

## Arrange data and read state
- Seed only the data the test needs, directly through `factory.CreateScopedService<CampusCanteenDbContext>()`
  using the domain factories (`MenuItem.Create`, `DailyMenu.Create`, `DailyMenuEntry.Create` + `AddEntry`)
  and `SaveChangesAsync`. Do not seed through other endpoints: a test exercises exactly one slice.
- Read persisted state after the request through a new `CreateScopedService<CampusCanteenDbContext>()`
  call with `AsNoTracking()` and `Include(menu => menu.Entries)` for daily menus. Never assert on the
  tracked instances used for seeding.

## Test cases
- Cover every existing use case (Create, Update, Delete, GetById, GetAll) with at least one success and
  every distinct expected failure the slice maps to HTTP (validation, not found, conflict/rule violation).
- Some slices have no expected failure (GetMenuItems and GetDailyMenus always return 200). For those,
  test an empty database (`[]`) and a populated, ordered result; do not invent a failure. Say so in the report.
- Use Arrange–Act–Assert with blank lines between blocks and no `if`/loops in test methods.

## Assertions (every test asserts status, body and database)
- Status: `response.StatusCode.Should().Be(HttpStatusCode.X)`.
- Body, using the actual contract from `ResultHttpMapper`:
  - JSON DTO: `ReadFromJsonAsync<TResponse>()` and assert the values.
  - Plain string error (`BadRequest<string>`, `Conflict<string>`): `ReadFromJsonAsync<string>()` equals the exact message.
  - `NotFound` / `NoContent` without body: `ReadAsStringAsync()` is empty.
  - `ValidationProblem`: deserialize into a local `record ValidationProblemBody(int Status, Dictionary<string, string[]> Errors)` and assert the exact key and messages.
  - Created: `response.Headers.Location!.OriginalString` equals the relative route. `Location` is a
    relative URI, so never use `PathAndQuery` or `AbsolutePath` on it.
- Database: for a success, assert the stored values; for every failure and every query, assert that the
  stored state still equals the seeded state (`BeEquivalentTo(seeded)`) or is still empty.

## Output example

```csharp
[Fact]
public async Task Given_ValidRequest_When_CreatingMenu_Then_ReturnsCreatedAndPersistsMenu()
{
    using var factory = new SqliteWebApplicationFactory();
    using var client = factory.CreateClient();
    var request = new CreateDailyMenuRequest(new DateOnly(2026, 10, 29), new TimeOnly(10, 0));

    using var response = await client.PostAsJsonAsync("/api/daily-menus", request);

    response.StatusCode.Should().Be(HttpStatusCode.Created);
    var body = await response.Content.ReadFromJsonAsync<CreateDailyMenuResponse>();
    body.Should().NotBeNull();
    body!.Date.Should().Be(request.Date);
    body.OrderCutoff.Should().Be(request.OrderCutoff);
    body.IsPublished.Should().BeFalse();
    response.Headers.Location!.OriginalString.Should().Be($"/api/daily-menus/{body.Id}");
    var stored = await factory.CreateScopedService<CampusCanteenDbContext>().DailyMenus
        .AsNoTracking()
        .Include(menu => menu.Entries)
        .SingleAsync();
    stored.Id.Should().Be(body.Id);
    stored.Date.Should().Be(request.Date);
    stored.Entries.Should().BeEmpty();
}
```

A failure test has the same shape: seed, send, assert status and exact error body, then assert the
database still equals the seeded state.

## Verification and report
- Run `dotnet build CampusCanteen/CampusCanteen.sln`, then
  `dotnet test CampusCanteen/CampusCanteen.Api.Tests --filter "FullyQualifiedName~CampusCanteen.Api.Tests.IntegrationTests"`,
  then the whole solution at least twice to show the tests are independent. Report actual counts; if the
  SDK is unavailable, say which checks did not run.
- If a test fails because the test is wrong, improve this skill and regenerate; do not hand-edit generated
  tests. If it fails because of production behavior, report it; do not weaken the assertion.
- Append to `PROMPTS.md`: exact prompt, skill used, generated files, skill changes with before/after and
  reason, observed problems, and the checks actually run by Claude versus checks run locally later.
