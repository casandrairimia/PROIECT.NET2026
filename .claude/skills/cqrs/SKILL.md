---
name: cqrs
description: Refactor CampusCanteen CRUD into commands, queries and DI handlers while preserving existing domain rules and HTTP contracts.
---

# CQRS for CampusCanteen

## Scope

Separate writes from reads with explicit handlers and small interfaces. Keep the
code suitable for a university project. Do not introduce MediatR, reflection-based
registration, event sourcing, separate databases or a generic CRUD framework.

- Create, Update and Delete are commands; GetById and GetAll are queries.
- Change only the requested resources and operations. The existence of Order
  domain classes does not authorize creating Order endpoints.
- EF Core migration, coverage reporting and other assignment skills are separate
  tasks. If asked only to edit the skill, do not refactor application code.

## Inspect the current project

Read repository instructions, project files, endpoints, request/response types,
domain methods, repository interfaces, DI registration and relevant tests.
Use the supplied project as the source of truth, not code from older generations.

The API is under `CampusCanteen/CampusCanteen.Api/` and tests are under
`CampusCanteen/CampusCanteen.Api.Tests/`. Confirm these paths before editing.
For each operation, identify the route and all HTTP responses: status, JSON shape,
messages, field errors and Location. Preserve these unless the user explicitly
requests a behavior change. Preserve domain invariants and JSON property names,
including the existing distinction between Create/Get `Title` and Update `Name`.

The current project already has asynchronous repositories and domain Result types.
Reuse them; do not undo teammates' refactoring to fit an older CQRS example.
If requirements still conflict after applying explicit user instructions, report
the conflict before changing public behavior.

## Structure and naming

Use one folder per use case, under `Features/<Resource>/<UseCase>/`:

```text
CampusCanteen/CampusCanteen.Api/
  Common/
    Cqrs/
      ICommandHandler.cs
      IQueryHandler.cs
      CqrsServiceCollectionExtensions.cs
    Http/
      ResultHttpMapper.cs
  Domain/
    Common/
      Result.cs
      Error.cs
      ErrorType.cs
  Features/
    MenuItems/
      MenuItemEndpoints.cs
      CreateMenuItem/
        CreateMenuItemRequest.cs
        CreateMenuItemCommand.cs
        CreateMenuItemHandler.cs
        CreateMenuItemResponse.cs
        CreateMenuItemEndpoint.cs
      GetMenuItemById/
        GetMenuItemByIdRequest.cs
        GetMenuItemByIdQuery.cs
        GetMenuItemByIdHandler.cs
        GetMenuItemByIdResponse.cs
        GetMenuItemByIdEndpoint.cs
    DailyMenus/
      DailyMenuEndpoints.cs
```

`Domain/Common/` contains existing types, not new copies. Apply the same slice
structure to Update, Delete and GetAll. Keep existing list operation names
`GetMenuItems` and `GetDailyMenus`.

- Use imperative command names such as `CreateMenuItemCommand`; query names start
  with Get, such as `GetDailyMenusQuery`.
- Request, response, command and query types are `sealed record`. A request without
  data may be parameterless; do not invent filters or a success body for 204.
- Use PascalCase for types, methods, properties and positional record parameters;
  camelCase for ordinary parameters and locals; `_camelCase` for private fields.
- Use one file per type, folder-aligned namespaces and the existing .NET version.
- Records and IReadOnlyList do not guarantee immutable contents. Copy collections
  at responsibility boundaries and expose protected IReadOnlyList values. Do not
  pass mutable domain entities as command data or query responses.
- A slice must not import another slice or invoke its handler. Shared application
  contracts belong in Common; shared business policies remain in Domain. Each query
  owns its response DTOs, including list element DTOs.
- Avoid redundant comments that repeat a type, method name or obvious code flow.
  Keep comments only when they explain a non-obvious decision or constraint, such
  as an intentional compatibility mapping. Do not add a comment to every record,
  projection or switch branch.

## Handler contracts and dependencies

Define these interfaces once in `Common/Cqrs/`:

```csharp
public interface ICommandHandler<TCommand, TResult>
{
    Task<TResult> HandleAsync(TCommand command, CancellationToken cancellationToken = default);
}

public interface IQueryHandler<TQuery, TResult>
{
    Task<TResult> HandleAsync(TQuery query, CancellationToken cancellationToken = default);
}
```

TResult is `Result<TResponse>` when data is returned, or `Result<bool>` for success
without a body; use Success(true) for the latter.

A handler implements one use case and depends on repository interfaces, never the
in-memory implementation, DbContext, ASP.NET, HttpContext or IResult.
Use await with existing AddAsync/GetByIdAsync/GetAllAsync/UpdateAsync/DeleteAsync
methods. Keep their contracts intact even if the in-memory implementation returns
Task.FromResult. Do not introduce Task.Run, .Result, .Wait() or async void.
Receive CancellationToken from the endpoint, check it at handler entry and forward
it to every repository call. Cancellation is not a validation failure.
Inject TimeProvider for time-based business rules; do not use static clock access.

## Results and validation

Reuse `Domain/Common/Result<T>`, Error and ErrorType. Do not create another Result
family in `Common/Results/` or individual slices.

- Result already exposes IsSuccess, IsFailure, Value, Error, Success(value) and
  Failure(error). Propagate existing errors with Result<TResponse>.Failure(error).
  Result does not have Validation, NotFound or Conflict factory methods.
- Error provides Code, Message, Type and Error.Validation/NotFound/Conflict factories.
  Preserve existing domain/repository error codes; use stable codes for new errors,
  such as MenuItem.NotFound. Do not expose stack traces or infrastructure details.
- Inspect actual namespaces: Result and Error currently use
  `CampusCanteen.Api.Domain.Common`, while ErrorType uses
  `CampusCanteen.Api.Domain`. Do not move types only to normalize namespaces.
- Keep these contracts independent of ASP.NET. If UpdateDailyMenu needs field
  errors, minimally extend the existing Error with optional .NET data while
  keeping existing callers compatible. Preserve all messages and field keys;
  do not create a parallel Result or reduce field errors to a single string.
- Access Value only on success and Error only on failure. Use existing factories
  such as MenuItem.Create and DailyMenu.Create instead of public constructors.

Handlers validate input needed for orchestration and check referenced resources
through repositories. Entities and domain policies retain invariants: positive
prices, valid stocks, duplicate dishes, status transitions and cancellation rules.
Do not move those rules into endpoints or duplicate them exclusively in handlers.
The domain already returns Result for expected failures: check and propagate these
results rather than wrapping them in validation try/catch blocks. Unexpected bugs
and infrastructure failures must not be disguised as validation errors.

Writes return Task<Result<bool>>, GetById returns Task<T?> and GetAll returns
Task<IReadOnlyList<T>>. Await and check the actual write result; a successful read
does not guarantee a later update/delete succeeds. Duplicate Add is Conflict;
missing Update/Delete is NotFound. Preserve the actual error while mapping it to
the operation's existing HTTP status, body and fixed messages when applicable.
Keep MenuItemDeletionPolicy in Domain, preserving rejection of referenced items
with HTTP 400. Do not introduce cascading deletes.

Validate changes before mutating state. An expected failure must not leave partial
changes; ConcurrentDictionary does not protect the mutable entities it contains.
Report any pre-existing violation separately and keep necessary fixes narrowly
scoped to validation before mutation.

## Null values in request collections

JSON can contain null collections and null elements despite C# non-nullable
annotations. Inspect nested request collections before projecting their members.
For example, both `Entries: [null]` and a mixture of valid entries and null entries
must not throw while constructing UpdateDailyMenuCommand.

Keep endpoint mapping null-safe: preserve a null collection or null element in
nullable command data instead of dereferencing it. The handler then returns a
validation Result before accessing members, checking references or mutating data.
This keeps validation decisions in the handler and HTTP translation in the endpoint.
Do not silently remove invalid elements or replace them with default objects.
String collections must reach existing domain validation without dereferencing
null strings during mapping.

The requested null-element fix intentionally changes previously unhandled invalid
input into HTTP 400. For UpdateDailyMenu, use the existing ValidationProblem shape
with the `entries` key and a clear message. Preserve all other HTTP contracts.

## Queries

Queries never mutate entities or call repository write methods. Project results
into response DTOs rather than returning domain entities. GetAll returns a
projected snapshot; an empty list succeeds with `[]`.
GetMenuItemById with Guid.Empty retains 404. GetDailyMenuById retains its existing
400 for Guid.Empty; do not generalize one operation's validation to every query.

## Endpoints and HTTP mapping

An endpoint binds HTTP data, safely constructs a command/query, awaits the injected
handler interface and maps its Result. It does not access repositories, construct
domain entities or enforce business rules.

Centralize HTTP mapping in `Common/Http/ResultHttpMapper.cs` using TypedResults and
explicit Results unions. Do not hide every response behind IResult. Generate only
the mapper methods and HTTP variants needed by requested operations. Use small
explicit methods or overloads for differing contracts, not a configurable mapping
framework or copied switches in every endpoint.

Existing examples:

| Operation | Success | Failure |
| --- | --- | --- |
| GetMenuItemById | 200 with response | 404 without body, including Guid.Empty |
| CreateMenuItem | 201 with response and Location | Validation/Conflict: 400 with string message |

Internal Conflict does not universally mean HTTP 409: CreateMenuItem keeps its
existing 400, whereas CreateDailyMenu already uses 409 for duplicate Add. Preserve
fixed duplicate messages even when they differ from repository Error.Message.
Retain ValidationProblem and existing error DTOs for operations that use them.
Create returns 201 with Location targeting GetById, such as `/api/menu-items/{id}`.
GetById/GetAll return 200; Delete returns 204. Preserve Update's existing 200 with
response; use 204 only for an existing bodyless contract. Retain `{id:guid}` routes;
malformed IDs may be rejected by routing before a handler runs.

## DI and route registration

Register each closed handler interface explicitly with AddScoped through one
AddCqrsHandlers(IServiceCollection) extension in Common/Cqrs, called by Program.cs.
Do not use service location or reflection scanning. Keep in-memory repositories
Singleton. Future storage migration should change infrastructure/DI, not handlers.
MenuItemEndpoints and DailyMenuEndpoints retain their MapGroup and map each route
exactly once. Remove replaced endpoint implementations and update references to
avoid duplicate registrations.

## Short query example

These snippets use existing domain Result types and repository interfaces. Put
each type in its own file and supply the actual namespaces/usings in full output.

```csharp
public sealed record GetMenuItemByIdQuery(Guid Id);

public sealed class GetMenuItemByIdHandler(IMenuItemRepository repository)
    : IQueryHandler<GetMenuItemByIdQuery, Result<GetMenuItemByIdResponse>>
{
    public async Task<Result<GetMenuItemByIdResponse>> HandleAsync(
        GetMenuItemByIdQuery query, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var item = await repository.GetByIdAsync(query.Id, cancellationToken);
        if (item is null)
            return Result<GetMenuItemByIdResponse>.Failure(
                Error.NotFound("MenuItem.NotFound", "Menu item not found."));

        return Result<GetMenuItemByIdResponse>.Success(new GetMenuItemByIdResponse(
            item.Id, item.Title, item.Description, item.Price,
            Array.AsReadOnly(item.Ingredients.ToArray()),
            Array.AsReadOnly(item.Allergens.ToArray())));
    }
}
```

## Short command example

```csharp
public sealed record CreateMenuItemCommand(
    string Title,
    string? Description,
    decimal Price,
    IReadOnlyList<string>? Ingredients,
    IReadOnlyList<string>? Allergens);

public sealed class CreateMenuItemHandler(IMenuItemRepository repository)
    : ICommandHandler<CreateMenuItemCommand, Result<CreateMenuItemResponse>>
{
    public async Task<Result<CreateMenuItemResponse>> HandleAsync(
        CreateMenuItemCommand command, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var created = MenuItem.Create(command.Title, command.Description, command.Price,
            command.Ingredients?.ToArray(), command.Allergens?.ToArray());
        if (created.IsFailure)
            return Result<CreateMenuItemResponse>.Failure(created.Error);

        var added = await repository.AddAsync(created.Value, cancellationToken);
        if (added.IsFailure)
            return Result<CreateMenuItemResponse>.Failure(added.Error);

        return Result<CreateMenuItemResponse>.Success(
            new CreateMenuItemResponse(created.Value.Id));
    }
}
```

The HTTP mapper preserves each operation's existing representation; it is not part
of either handler. Explicit DI registers each handler with its closed interface.

## Verification

When execution is available, build and run existing tests before and after changes
to distinguish pre-existing failures from regressions. State clearly which checks
could not run; do not claim success or coverage without evidence.
Compare changed operations' success, missing-resource, validation and conflict
cases, including status, bodies, field errors, Location and unchanged state after
rejection. Confirm empty GetAll returns 200 with `[]`. Include null collections,
null elements and mixed valid/null entries; verify 400 and no partial mutation for
the requested null-element fix. Do not weaken tests to conceal regressions.
Check that endpoints no longer use repositories, handlers do not depend on ASP.NET
or infrastructure, queries do not write and DI resolves every handler. Inspect
comments for redundant descriptions of obvious code before delivery.
