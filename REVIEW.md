# Code review

Tabelele de mai jos sunt produse de skill-ul `code-review` (`.claude/skills/code-review/SKILL.md`).

## CampusCanteen (repo-ul nostru)

Rulat pe 2026-10-29, branch `run/skill4`, după iterația 3 a skill-ului `cqrs` (Conflict → 409, uniuni HTTP
fără ramuri moarte, fără record-uri `*Request` nefolosite) și regenerarea testelor afectate cu skill-ul
`integration-testing`. Rularea anterioară pe același repo avea 21 findings (Critical: 3, Major: 3, Minor: 15);
istoricul este în `PROMPTS.md`.

**Summary:** 11 findings — Critical: 1, Major: 0, Minor: 10
**Verification:** scope: whole repository; build: passed; tests: failed 1/283 (282 passed)

| # | File:Line | Severity | Category | Problem | Proposed fix |
|---|---|---|---|---|---|
| 1 | CampusCanteen/CampusCanteen.Api.Tests/Features/DeleteEndpointsTests.cs:56 | Critical | Test quality | The legacy test `GivenReferencedMenuItem_WhenDeletingMenuItem_ThenReturns400AndPreservesBothResources` still expects 400. The API now returns 409 for a referenced item, so the test fails. | Delete this legacy file: `IntegrationTests/MenuItems/DeleteMenuItemEndpointTests.cs` already covers every case with the 409 contract. |
| 2 | CampusCanteen/CampusCanteen.Api.Tests/Domain/ResultValidationTests.cs:7 | Minor | Test quality | The class tests in-memory repositories (Infrastructure) but sits in `Domain/`, so the test folders no longer mirror production. | Move it to `Infrastructure/` or merge it into `InMemory*RepositoryTests`. |
| 3 | CampusCanteen/CampusCanteen.Api.Tests/Domain/ResultValidationTests.cs:10 | Minor | Naming | The test method `Repositories_WithNullEntity_ReturnValidationFailures` does not follow `Given_<State>_When_<Action>_Then_<Expected>`. | Rename to `Given_NullEntity_When_Writing_Then_ReturnsValidationFailure`. |
| 4 | CampusCanteen/CampusCanteen.Api.Tests/Domain/ResultValidationTests.cs:34 | Minor | Test quality | `Repository_DistinguishesConflictFromNotFound` checks add, duplicate add, delete of a missing item and get in one test, with no Arrange/Act/Assert blocks. | Split it into one test per behavior, with blank lines between Arrange, Act and Assert. |
| 5 | CampusCanteen/CampusCanteen.Api.Tests/Features/DeleteEndpointsTests.cs:27 | Minor | Naming | `GivenExistingMenuItem_WhenDeletingMenuItem_ThenReturns204WithEmptyBody` is missing the underscores the `Given_<State>_When_<Action>_Then_<Expected>` format requires. | Remove this legacy file together with finding 1, since `IntegrationTests/` covers these cases. |
| 6 | CampusCanteen/CampusCanteen.Api.Tests/Features/GetDailyMenusEndpointTests.cs:7 | Minor | Naming | `GetDailyMenusEndpointTests` tests `GetDailyMenusHandler` directly, not the endpoint. It also sits outside `Features/DailyMenus/GetDailyMenus/`, so its name and folder are misleading. | Merge it into `Features/DailyMenus/GetDailyMenus/GetDailyMenusHandlerTests.cs` and delete this file. |
| 7 | CampusCanteen/CampusCanteen.Api.Tests/Features/GetDailyMenusEndpointTests.cs:10 | Minor | Naming | `GivenNoMenus_WhenHandlingGetDailyMenus_ThenReturnsEmptyOkResponse` is missing the underscores of the `Given_When_Then` format. | Rename to `Given_NoMenus_When_Handling_Then_ReturnsEmptyList`. |
| 8 | CampusCanteen/CampusCanteen.Api.Tests/Features/MenuItemEndpointsTests.cs:25 | Minor | Naming | The test method `Create_WithValidDetails_PersistsNormalizedItem` does not follow `Given_When_Then`. | Remove this legacy file, which duplicates `IntegrationTests/MenuItems/`, or rename the test to `Given_ValidDetails_When_CreatingMenuItem_Then_PersistsNormalizedItem`. |
| 9 | CampusCanteen/CampusCanteen.Api.Tests/Infrastructure/EfDailyMenuRepositoryTests.cs:20 | Minor | Naming | `GivenPublishedMenuWithReservation_WhenReadInFreshContext_ThenStateRoundTrips` is missing the underscores of the `Given_When_Then` format. Same issue in 3 more files, e.g. CampusCanteen/CampusCanteen.Api.Tests/Infrastructure/EfMenuItemRepositoryTests.cs:15. | Rename to the `Given_<State>_When_<Action>_Then_<Expected>` form, and tighten the naming rule in the efcore-sqlite-repositories skill. |
| 10 | CampusCanteen/CampusCanteen.Api/Program.cs:39 | Minor | Slice boundaries | The template `/weatherforecast` endpoint and the `WeatherForecast` record are still in `Program.cs`, outside any slice and unrelated to the domain. | Remove the endpoint, the `summaries` array and the `WeatherForecast` record. |
| 11 | CampusCanteen/CampusCanteen.Api/Repositories/InMemoryDailyMenuRepository.cs:7 | Minor | Slice boundaries | This is a duplicate of `Infrastructure/InMemoryDailyMenuRepository.cs` in another namespace. Only `ResultValidationTests` references it, so it is an unused leftover type. | Delete the `Repositories/` folder and the `alternateMenus` reference in `ResultValidationTests.cs:14`. |

## Repo-ul colegului

Încă nerulat.
