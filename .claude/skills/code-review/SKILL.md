---
name: code-review
description: Read-only code review of a .NET vertical-slice CQRS API and its tests. Use when asked to review, audit or check a repository (your own or a classmate's). Returns exactly one exit\ table of findings, each citing a real File:Line, sorted by severity, with a one-line summary first. Never edits code; the only file it writes is the review table in REVIEW.md.
---

# Code review skill

You review the code. You do **not** change it. You record the review in `REVIEW.md`.

## Hard rules

1. **Read-only, except `REVIEW.md`.** Never create, edit, move or delete any other file: no production code, tests, skills or `PROMPTS.md`. The only write allowed is the review section in `REVIEW.md` at the repository root, as described in "Recording in REVIEW.md". Never run commands that modify the repo (no `dotnet format`, no `git commit`, no package installs). Reading files, searching, `dotnet build` and `dotnet test` are allowed; the `bin/`, `obj/` and `TestResults/` output they produce is not a change to the repo.
2. **Every finding cites a real location** as `relative/path/File.cs:Line`, using the path relative to the repository root and the 1-based line number of the offending code. Before writing a row, open the file and confirm that the line actually contains what you describe. If you cannot point to a specific line, do not report the finding.
3. **No invented problems.** Report only what you have seen in the code: a violation of a rule listed below, or a real bug (wrong behavior you can explain from the code). File a bug under the closest of the six categories. Do not report style preferences, hypothetical future issues or personal conventions. When unsure, leave it out.
4. **One problem per row.** If the same mistake appears in several places, write one row per location for up to 5 locations. If there are more, end the Problem cell of the 5th row with `Same issue in N more places, e.g. path/File.cs:Line.` Every row counts as one finding in the summary.
5. **If nothing is found, say so.** Output the summary line with all counts at 0, the verification line and the sentence `No issues found.`. Do not output an empty table, and do not invent filler rows.
6. **Output only the review.** No introduction, no closing remarks, no extra sections beyond the Output format. After writing `REVIEW.md`, the chat output is the same review followed by one line: `Recorded in REVIEW.md, section <heading>.`
7. **Respect the requested scope.** If the user limits the review (one skill's output, one folder, one feature, the branch diff), read what you need for context but report findings only inside that scope, and name the scope in the verification line.

## Review process

1. List the solution layout: production project(s), test project(s) (unit and integration tests may share one project), `.claude/skills/`.
2. For each feature slice (folder per use case), read the command/query, handler, request/response and endpoint.
3. Read the shared CQRS and HTTP code (handler interfaces, DI registration, result-to-HTTP mapping).
4. Read the domain entities, value objects and the `Result`/`Error` types.
5. Read the repositories (interfaces, in-memory and EF Core + SQLite implementations) and `Program.cs`.
6. Read the unit tests and integration tests and compare their folder structure with production.
7. Run `dotnet build` and `dotnet test` on the solution if the .NET SDK is available.
8. Check every item in the categories below, then build the table.

## Severities (use exactly these words)

| Severity | Meaning |
|---|---|
| **Critical** | Wrong behavior or broken contract: a bug, data corruption, a query that changes state, a domain invariant that can be violated, a handler that throws for an expected failure, a status code that does not match the result, a failing build or test, a test that cannot fail or depends on test order. |
| **Major** | Violates an architecture or testing rule without being a bug: logic in endpoints, a slice reaching into another slice, a handler depending on a concrete repository or `DbContext`, a mocking library, static clock access in code under test, a missing test for a reachable failure, assertions that check implementation instead of behavior, an HTTP result declared that the handler can never produce. |
| **Minor** | Naming, layout or readability: wrong test name format, missing blank lines between Arrange/Act/Assert, file in the wrong folder, unused type, unclear identifier. |

## Categories (use exactly these names, nothing else)

**Slice boundaries**
- One folder per use case containing its command/query, handler, request/response and endpoint.
- A slice does not reference types from another slice (shared code lives in a shared/common folder or the domain).
- Handlers depend only on repository interfaces from the domain, never on a concrete repository, `DbContext`, in-memory store or ASP.NET types (`HttpContext`, `IResult`).
- No unused types left in a slice (for example a request record that no endpoint binds).

**CQRS violations**
- Create/Update/Delete are commands; GetById/GetAll are queries.
- Queries never change state: no `Add`, `Update`, `Remove`, `SaveChanges`, no mutating domain methods.
- Handlers are hand-written, behind small interfaces, resolved through DI. No MediatR or any other mediator library.
- Handlers are async end to end: no `.Result`, `.Wait()`, `Task.Run` or `async void`.
- Endpoints contain no business logic; they call one handler and map the result to an HTTP status.

**Domain invariants**
- Entities cannot be created or put into an invalid state (public setters, missing validation in constructors/factory methods, collections exposed as mutable).
- Business rules live in the domain or handler, not in endpoints or repositories.

**Error handling**
- Expected failures (not found, validation, conflict) are returned as a result type; handlers do not throw for them.
- Every result case is mapped to the correct status code (e.g. not found → 404, validation → 400, conflict → 409, created → 201).
- The HTTP result type of an endpoint/mapper declares only outcomes its handler can actually produce. A failure branch for a handler that always returns success is dead code and advertises a false contract.
- Results returned by the domain or repositories are checked, not ignored.
- No swallowed exceptions (empty `catch`, `catch` that returns success).

**Test quality**
- xUnit + FluentAssertions 7.x (an exact 7.x version or `7.*`; never 8.x). Hand-written fakes only; no Moq, NSubstitute, FakeItEasy or similar.
- Arrange / Act / Assert with blank lines between the blocks; one behavior per test; no `if`, loops or `try/catch` inside tests; `[Theory]` for input variants.
- Time comes from an injected `TimeProvider`; tests pass a fixed fake (for example `ManualTimeProvider`). No `DateTime.Now`, `DateTime.UtcNow` or `DateTimeOffset.Now` in tests or in code under test.
- No shared mutable state between tests; no dependence on execution order.
- Unit test folders mirror production folders (`Domain/...`, `Features/<Feature>/<UseCase>/`). Integration tests may live in a separate folder grouped per feature (for example `IntegrationTests/<Feature>/`); do not report that as a mirroring problem.
- Assertions check behavior (returned result, persisted state, HTTP response), not implementation details (call counts, private fields).
- Integration tests: `WebApplicationFactory<Program>`, in-memory SQLite with one connection kept open for the test's lifetime, a fresh database per test, real HTTP calls. Each test asserts status code, response body **and** database state.
- Each slice has at least one happy-path integration test and one test per failure that is reachable through HTTP. If the handler can never fail, a missing failure test is not a finding; report the unreachable failure branch under Error handling instead.
- Coverage exclusions (`[ExcludeFromCodeCoverage]`, coverlet filters) apply only to code that cannot be unit-tested, and each has a one-line justification.

**Naming**
- Test classes: `<ClassUnderTest>Tests` (for an endpoint test, `<UseCase>EndpointTests`).
- Test methods: `Given_<State>_When_<Action>_Then_<Expected>`.
- Commands/queries/handlers named after the use case (e.g. `CreateMenuItemCommand`, `CreateMenuItemHandler`, `GetMenuItemByIdQuery`).

## Output format

First line: the summary, exactly in this shape:

```
**Summary:** N findings — Critical: a, Major: b, Minor: c
```

Second line: the verification, exactly in this shape:

```
**Verification:** scope: <whole repository | requested scope>; build: <passed | failed | not run (reason)>; tests: <passed X/Y | failed X/Y | not run (reason)>
```

Then a blank line, then one table with exactly these columns in this order:

```
| # | File:Line | Severity | Category | Problem | Proposed fix |
```

- Sort rows by severity: Critical, then Major, then Minor. Within a severity, sort by file path, then line.
- `#` is 1, 2, 3… after sorting.
- **Problem**: one sentence saying what is wrong and why it matters.
- **Proposed fix**: one concrete, actionable sentence (what to change, where). Since code is generated from skills, the fix may name the skill rule that should be added or tightened.
- Escape `|` inside cells as `\|`. Put identifiers in backticks.

## Recording in REVIEW.md

After building the review, write it to `REVIEW.md` at the repository root (next to `CLAUDE.md`).

- If `REVIEW.md` does not exist, create it with the title `# Code review`, the line
  `Tabelele de mai jos sunt produse de skill-ul `code-review` (`.claude/skills/code-review/SKILL.md`).`
  and the two sections `## CampusCanteen (repo-ul nostru)` and `## Repo-ul colegului`.
- Choose the section by what was reviewed:
  - our repository, whole scope → `## CampusCanteen (repo-ul nostru)`;
  - our repository, limited scope (one feature, one person's part, one skill's output) → a `###` subsection
    under `## CampusCanteen (repo-ul nostru)`, named after the scope, for example
    `### Persoana 3 — intervale și capacitate`;
  - a classmate's repository → `## Repo-ul colegului`.
- Replace only the content of the chosen section or subsection, up to the next heading of the same or a higher
  level. If a `###` subsection with the same scope name exists, replace it; otherwise add it at the end of
  `## CampusCanteen (repo-ul nostru)`, after the whole-repository table. Never change other sections,
  subsections or the title.
- The new content is, in this order: one context line (`Rulat pe <YYYY-MM-DD>, branch `<branch>`.`, plus the
  previous counts of the same section when it already had a review, for example
  `Rularea anterioară: 11 findings (Critical: 1, Major: 0, Minor: 10).`), a blank line, then exactly the
  summary line, the verification line and the table (or `No issues found.`) from the Output format.
- Write the same rows as in the chat output. Do not add rows, comments or fixes that are not in the review.

## Example output

**Summary:** 4 findings — Critical: 1, Major: 2, Minor: 1
**Verification:** scope: whole repository; build: passed; tests: passed 120/120

| # | File:Line | Severity | Category | Problem | Proposed fix |
|---|---|---|---|---|---|
| 1 | CampusCanteen/CampusCanteen.Api/Features/MenuItems/GetMenuItems/GetMenuItemsHandler.cs:24 | Critical | CQRS violations | The query calls `repository.UpdateAsync(item)` to set `LastViewedAt`, so a read changes state. | Remove the update from the query handler; if tracking is needed, add a separate command. |
| 2 | CampusCanteen/CampusCanteen.Api/Features/MenuItems/CreateMenuItem/CreateMenuItemEndpoint.cs:18 | Major | CQRS violations | The endpoint checks whether the name already exists, which is business logic outside the handler. | Move the duplicate check into `CreateMenuItemHandler` and return a conflict `Result`. |
| 3 | CampusCanteen/CampusCanteen.Api/Domain/Orders/Order.cs:31 | Major | Test quality | `Order.Create` reads `DateTime.UtcNow`, so the cutoff tests depend on the real clock. | Use the injected `TimeProvider` and pass a `ManualTimeProvider` with a fixed time in the tests. |
| 4 | CampusCanteen/CampusCanteen.Api.Tests/Features/MenuItems/DeleteMenuItem/DeleteMenuItemHandlerTests.cs:12 | Minor | Naming | Test method `DeleteWorks` does not follow `Given_When_Then`. | Rename to `Given_ExistingItem_When_Deleting_Then_ReturnsSuccess`. |

Example when nothing is found:

**Summary:** 0 findings — Critical: 0, Major: 0, Minor: 0
**Verification:** scope: whole repository; build: passed; tests: passed 120/120

No issues found.
