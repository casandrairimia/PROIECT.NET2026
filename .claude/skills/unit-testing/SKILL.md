---
name: unit-testing
description: >-
  Generates xUnit unit tests for CampusCanteen domain types and CQRS handlers.
  Use after the CQRS handlers are available to test business behavior, expected
  failures, and state changes without HTTP or a real database.
---

# Unit Testing for CampusCanteen

## Scope

Generate unit tests for domain types and CQRS handlers in
`CampusCanteen/CampusCanteen.Api/`. Do not generate or modify production code,
integration tests, endpoint tests, repository implementations, or persistence
code. Endpoints are covered by the integration-testing skill.

The assignment requires every line of production and test code to be generated
by Claude using a skill. Generate test code with this skill; do not hand-edit
generated tests. If a test is wrong or incomplete, update this skill and
regenerate the affected tests.

Before writing tests, inspect the current production types, public behavior,
handler interfaces, repository interfaces, project files, test layout, and
existing tests. Follow the actual checked-out code; do not assume a PR or
planned refactor has already been merged. Run this skill only when the domain
and handlers for its requested scope are available.

## Test project and dependencies

- Use the existing xUnit test project and its current target framework.
- Use FluentAssertions with the latest available stable **7.x** version, pinned
  to an exact version in the test project. Do not use FluentAssertions 8 or
  later; the assignment requires the Apache 2.0-licensed 7.x line.
- Reuse the existing test SDK and coverage tooling when present. Add only the
  test-project dependencies needed to run the tests and measure coverage.
- Do not add a mocking library, test framework, or production dependency.

## Layout and names

- Mirror production folders under `CampusCanteen.Api.Tests/`: domain tests go
  under `Domain/`; handler tests go under `Features/<Feature>/<UseCase>/`.
  Follow existing namespaces and naming patterns where they do not conflict
  with the required test names.
- Name each class `<ClassUnderTest>Tests`, for example
  `MenuItemTests` or `CreateMenuItemHandlerTests`.
- Name every test method
  `Given_<state>_When_<action>_Then_<expected>`, for example
  `Given_ExpiredReservation_When_Confirming_Then_ReturnsConflict`.
- Use PascalCase for the words in test method names and underscores only to
  separate the Given, When, and Then clauses.

## Test design

- Use Arrange–Act–Assert, with a blank line between each block. Keep each test
  focused on one behavior and make the asserted outcome explicit.
- Assert observable behavior: returned values and error types/codes, resulting
  entity state, repository state, and relevant side effects. Avoid asserting
  private implementation details or merely checking that a method was called.
- Do not put `if`, loops, or other conditional test logic in test methods. Use
  `[Theory]` and `[InlineData]` for input variants; keep setup helpers simple
  and deterministic.
- Do not depend on test execution order, shared mutable state, wall-clock time,
  network access, or an external database. Each test creates and owns the data
  it needs.
- Use hand-written fakes for repository interfaces when a handler needs a
  dependency. Keep fakes small and deterministic, and assert behavior through
  their resulting state. Do not use mocks or mock-based verification.
- Reuse `ManualTimeProvider` from `Fakes/` when code depends on time. Never
  use `DateTime.Now`, `DateTimeOffset.Now`, sleeps, or the system clock to
  test time-dependent behavior. Supply explicit dates, times, and time zones.
- Test expected domain and handler failures as returned results, not thrown
  exceptions. Assert that a failed command leaves relevant state unchanged.
- For queries, assert the returned DTO data and that repository/domain state
  remains unchanged.
- Exercise success, validation, not-found, and conflict outcomes wherever the
  domain or handler supports them. Cover boundary values and failure cases
  that protect domain invariants; do not invent behavior that the production
  contract does not define.
- Test public behavior. Do not write unit tests for Minimal API routing,
  serialization, HTTP status mapping, or DI composition; those belong in
  integration tests.

## Coverage requirements

- Achieve 100% line and branch coverage for all domain code and CQRS handler
  code in scope. Include success and failure paths, not just the happy path.
- Measure coverage with the project's existing Coverlet setup and generate a
  readable report (for example, with ReportGenerator). Record the command and
  report location in the final handoff; do not claim coverage that was not
  measured.
- Do not exclude domain or handler code to reach the threshold. The only
  allowed exclusions are `Program.cs` and generated code; list every exclusion
  in the coverage report with a one-line justification. Endpoints are tested
  by integration tests, not excluded as a workaround for missing unit tests.
- Do not alter production behavior, remove logic, or weaken assertions merely
  to improve coverage numbers. If a branch cannot be exercised because of a
  production defect or inaccessible design, report the exact limitation rather
  than silently excluding it.

## Expected output example

For the existing `MenuItem.Create` behavior, generate a test like this:

```csharp
public class MenuItemTests
{
    [Fact]
    public void Given_PaddedTitle_When_CreatingMenuItem_Then_TrimsTitle()
    {
        string title = "  Soup  ";

        var result = MenuItem.Create(title, "Description", 12m, ["Vegetables"], []);

        result.IsSuccess.Should().BeTrue();
        result.Value.Title.Should().Be("Soup");
    }
}
```

Use the actual production API and namespace when generating the complete test
file. The example illustrates naming, AAA spacing, and behavior-focused
FluentAssertions without redundant comments; do not copy it if the checked-out
domain contract differs.

## Verification and prompt log

- Run the focused unit-test project after generation. Also run coverage for the
  generated unit tests. Report command results accurately; if the SDK or
  dependencies are unavailable, say which checks were not run.
- Review coverage output for every domain and handler type. When coverage is
  below 100%, add or correct tests by revising this skill and regenerating;
  do not hand-edit generated test code.
- Add a concise entry to the repository's `PROMPTS.md` recording the request,
  this skill's version/use, what tests were generated, any skill changes and
  why, and the verification actually performed. Distinguish Claude's checks
  from checks run locally.
- Keep comments in generated tests only when they clarify a non-obvious
  decision. Do not add comments that merely narrate Arrange, Act, and Assert;
  the blank-line-separated structure should make those blocks clear.
