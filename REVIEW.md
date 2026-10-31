# Code review

Tabelele de mai jos sunt produse de skill-ul `code-review` (`.claude/skills/code-review/SKILL.md`).

## CampusCanteen (repo-ul nostru)

Rulat pe 2026-10-29, branch `run/skill4`, după iterația 3 a skill-ului `integration-testing`, care a actualizat
testul vechi `Features/DeleteEndpointsTests.cs` la contractul 409. Rularea anterioară pe același repo avea
11 findings (Critical: 1, Major: 0, Minor: 10); istoricul este în `PROMPTS.md`.

**Summary:** 10 findings — Critical: 0, Major: 0, Minor: 10
**Verification:** scope: whole repository; build: passed; tests: passed 283/283

| # | File:Line | Severity | Category | Problem | Proposed fix |
|---|---|---|---|---|---|
| 1 | CampusCanteen/CampusCanteen.Api.Tests/Domain/ResultValidationTests.cs:7 | Minor | Test quality | The class tests in-memory repositories (Infrastructure) but sits in `Domain/`, so the test folders no longer mirror production. | Move it to `Infrastructure/` or merge it into `InMemory*RepositoryTests`. |
| 2 | CampusCanteen/CampusCanteen.Api.Tests/Domain/ResultValidationTests.cs:10 | Minor | Naming | The test method `Repositories_WithNullEntity_ReturnValidationFailures` does not follow `Given_<State>_When_<Action>_Then_<Expected>`. | Rename to `Given_NullEntity_When_Writing_Then_ReturnsValidationFailure`. |
| 3 | CampusCanteen/CampusCanteen.Api.Tests/Domain/ResultValidationTests.cs:34 | Minor | Test quality | `Repository_DistinguishesConflictFromNotFound` checks add, duplicate add, delete of a missing item and get in one test, with no Arrange/Act/Assert blocks. | Split it into one test per behavior, with blank lines between Arrange, Act and Assert. |
| 4 | CampusCanteen/CampusCanteen.Api.Tests/Features/DeleteEndpointsTests.cs:27 | Minor | Naming | `GivenExistingMenuItem_WhenDeletingMenuItem_ThenReturns204WithEmptyBody` is missing the underscores the `Given_<State>_When_<Action>_Then_<Expected>` format requires. Same issue in 9 more places, e.g. CampusCanteen/CampusCanteen.Api.Tests/Features/DeleteEndpointsTests.cs:49. | Remove this legacy file, since `IntegrationTests/MenuItems/DeleteMenuItemEndpointTests.cs` and `IntegrationTests/DailyMenus/DeleteDailyMenuEndpointTests.cs` cover these cases, or rename the methods to the `Given_When_Then` form. |
| 5 | CampusCanteen/CampusCanteen.Api.Tests/Features/GetDailyMenusEndpointTests.cs:7 | Minor | Naming | `GetDailyMenusEndpointTests` tests `GetDailyMenusHandler` directly, not the endpoint. It also sits outside `Features/DailyMenus/GetDailyMenus/`, so its name and folder are misleading. | Merge it into `Features/DailyMenus/GetDailyMenus/GetDailyMenusHandlerTests.cs` and delete this file. |
| 6 | CampusCanteen/CampusCanteen.Api.Tests/Features/GetDailyMenusEndpointTests.cs:10 | Minor | Naming | `GivenNoMenus_WhenHandlingGetDailyMenus_ThenReturnsEmptyOkResponse` is missing the underscores of the `Given_When_Then` format. | Rename to `Given_NoMenus_When_Handling_Then_ReturnsEmptyList`. |
| 7 | CampusCanteen/CampusCanteen.Api.Tests/Features/MenuItemEndpointsTests.cs:25 | Minor | Naming | The test method `Create_WithValidDetails_PersistsNormalizedItem` does not follow `Given_When_Then`. | Remove this legacy file, which duplicates `IntegrationTests/MenuItems/`, or rename the test to `Given_ValidDetails_When_CreatingMenuItem_Then_PersistsNormalizedItem`. |
| 8 | CampusCanteen/CampusCanteen.Api.Tests/Infrastructure/EfDailyMenuRepositoryTests.cs:20 | Minor | Naming | `GivenPublishedMenuWithReservation_WhenReadInFreshContext_ThenStateRoundTrips` is missing the underscores of the `Given_When_Then` format. Same issue in 3 more files, e.g. CampusCanteen/CampusCanteen.Api.Tests/Infrastructure/EfMenuItemRepositoryTests.cs:15. | Rename to the `Given_<State>_When_<Action>_Then_<Expected>` form, and tighten the naming rule in the efcore-sqlite-repositories skill. |
| 9 | CampusCanteen/CampusCanteen.Api/Program.cs:39 | Minor | Slice boundaries | The template `/weatherforecast` endpoint and the `WeatherForecast` record are still in `Program.cs`, outside any slice and unrelated to the domain. | Remove the endpoint, the `summaries` array and the `WeatherForecast` record. |
| 10 | CampusCanteen/CampusCanteen.Api/Repositories/InMemoryDailyMenuRepository.cs:7 | Minor | Slice boundaries | This is a duplicate of `Infrastructure/InMemoryDailyMenuRepository.cs` in another namespace. Only `ResultValidationTests` references it, so it is an unused leftover type. | Delete the `Repositories/` folder and the `alternateMenus` reference in `ResultValidationTests.cs:14`. |

### Persoana 3 — intervale și capacitate

Rulat pe 2026-10-31, branch `feature3/intervals-capacity`.

**Summary:** 5 findings — Critical: 0, Major: 4, Minor: 1
**Verification:** scope: requested scope (Persoana 3 — PickupWindow domain, IPickupWindowRepository, Features/PickupWindows, ResultHttpMapper new method, EF config + EfPickupWindowRepository, DI/Program, their tests, OrderTests changes); build: passed; tests: passed 332/332

| # | File:Line | Severity | Category | Problem | Proposed fix |
|---|---|---|---|---|---|
| 1 | CampusCanteen/CampusCanteen.Api/Features/PickupWindows/SetPickupWindowCapacity/SetPickupWindowCapacityEndpoint.cs:17 | Major | Error handling | The endpoint declares `NotFound`, but no operation ever deletes a `PickupWindow`, so `UpdateAsync` cannot return `PickupWindow.NotFound` after a successful `GetByStartAsync`; the 404 branch is dead and advertises a false contract. | Drop `NotFound` from this union and from `ToOkWithValidationAndConflictResult`, and add a `cqrs` skill rule that unions follow the operations that actually exist for the resource. |
| 2 | CampusCanteen/CampusCanteen.Api/Infrastructure/Persistence/Configurations/PickupWindowConfiguration.cs:25 | Major | Domain invariants | The unique shadow column `StartsAtUtcTicks` is filled only in `EfPickupWindowRepository.AddAsync`, so any other insert of a `PickupWindow` stores 0, which breaks lookups and collides on the unique index; `IntegrationTestData.cs:64` already has to copy this step by hand. | Fill the column centrally (for example in a `CampusCanteenDbContext.SaveChangesAsync` override for added `PickupWindow` entries), and state that rule in the `efcore-sqlite-repositories` skill. |
| 3 | CampusCanteen/CampusCanteen.Api/Infrastructure/Repositories/EfPickupWindowRepository.cs:46 | Major | Test quality | The `UNIQUE` race branch that maps to `PickupWindow.DuplicateStart` has no test at any level, unlike `EfDailyMenuRepositoryTests` for menus. | Generate `Infrastructure/EfPickupWindowRepositoryTests.cs` with `SqliteTestDatabase` and two contexts inserting the same start instant. |
| 4 | CampusCanteen/CampusCanteen.Api/Infrastructure/Repositories/EfPickupWindowRepository.cs:114 | Major | Test quality | The `DbUpdateConcurrencyException` branch, which protects `Version` when two writers change the same window, is never tested, so a missing `IsConcurrencyToken` would go unnoticed. | In the same repository test class, load the window in two contexts, save a change in one, and assert `PickupWindow.ConcurrencyConflict` and unchanged stored state for the other. |
| 5 | CampusCanteen/CampusCanteen.Api.Tests/Domain/Orders/OrderTests.cs:152 | Minor | Naming | `Given_PickupEndingAfterMidnight_...` now uses a 23:45 window that ends exactly at 00:00, so the name no longer describes the state being tested. | Rename to `Given_PickupEndingAtMidnight_When_CreatingOrder_Then_ReturnsValidationError` when the test is regenerated. |

## Repo-ul colegului

Încă nerulat.
