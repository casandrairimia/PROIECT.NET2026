# CampusCanteen on .NET 11

The API, xUnit test project, and DemandSeed utility target `net11.0`. Verification on November 27, 2026 used SDK 11.0.100 and runtime 11.0.0. From the repository root, `dotnet --version` reports the SDK selected by `global.json`, which accepts stable patches from the 11.0.1xx feature band. [Download .NET 11 for Windows, Linux, and macOS](https://dotnet.microsoft.com/en-us/download/dotnet/11.0)

## Project-specific changes

| Area | .NET 10 configuration | .NET 11 configuration and project impact |
| --- | --- | --- |
| Build and support | `net10.0`, SDK selected by each workstation, .NET 10 LTS | `net11.0`, a shared SDK for development and CI, and .NET 11 STS. Both releases reach end of support on November 14, 2028. [Microsoft support policy](https://dotnet.microsoft.com/en-us/platform/support/policy) |
| HTTP API | JWT Bearer and OpenAPI 10.0.12. `AddOpenApi()` generated OpenAPI 3.1 by default. | Package versions 11.0.0. In Development, `GET /openapi/v1.json` returned version 3.2.0 and 51 paths. Order routes describe operations with `WithName` and `WithSummary`. [OpenAPI version change](https://learn.microsoft.com/en-us/aspnet/core/breaking-changes/11/openapi-version-default-3-2) |
| Persistence | EF Core SQLite and Design 10.0.12. The profile allergen list was configured with `Property`. | EF Core 11.0.0 explicitly uses `PrimitiveCollection(p => p.Allergens)`. The JSON column and SQL default `'[]'` match the existing model. The migration test also checks `HasPendingModelChanges()`. [EF Core 11 breaking changes](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-11.0/breaking-changes) |
| Tests | MVC Testing 10.0.12, Test SDK 17.14.1, xUnit adapter 3.1.4, and Coverlet 6.0.4 | MVC Testing 11.0.0, Test SDK 18.12.0, adapter 4.0.1, and Coverlet 10.1.1. The order-history test uses parameterized `ExecuteSqlAsync` to cover the legacy date format. |
| Forecasting | ML.NET TimeSeries and MKL Redist 6.0.0. The algorithm depends on process architecture. | The same 6.0.0 packages run in the migrated application. On x64, SSA trains the ML.NET model with MKL. On ARM64, existing code calculates the mean of the last 35 observations and its associated interval. The HTTP contract uses `model=ssa` on both architectures. [ML.NET TimeSeries](https://www.nuget.org/packages/Microsoft.ML.TimeSeries/6.0.0) |

## Existing database verification

I created a consistent copy of the development database with the SQLite backup API and opened the source read-only. The copy contained ten EF Core 10.0.12 migrations, 80 menu items, four orders, and 10,890 synthetic observations. After starting the API with EF Core 11, the complete SQL dump had the same SHA-256 hash. `PRAGMA integrity_check` returned `ok`, and `PRAGMA foreign_key_check` returned no rows.

DemandSeed then generated 2,715 observations per scenario for `realistic`, `noise`, `trend`, and `shock`, covering 181 operating days on that copy. Row counts in the operational tables remained unchanged after generation.

For databases with pending migrations, `PersistenceMigrationTests` starts from the initial migration schema with a menu whose initial stock is 7 and available stock is 4. It initializes the database twice and checks the menu and entry identifiers, stock values, and complete migration history. The project also documents a separate procedure for older databases created with `EnsureCreated`. [SQLite migration procedure](database-migrations.md)

## Forecasting on verified environments

| Environment | Verification performed | Result |
| --- | --- | --- |
| Native Windows ARM64 | Release solution build and full backend test suite, including migrations, JWT, and forecasting | 714 tests passed, none skipped. Build completed without warnings. |
| Windows x64 emulated on ARM64 | x64 test host with `FullyQualifiedName~Forecast`, including SSA training and an authenticated HTTP request as kitchen staff | 22 tests passed, none skipped. Native MKL libraries were exercised. |
| Ubuntu 24.04 ARM64 under WSL 2 | DemandSeed against a temporary database, Linux API startup, and the authenticated request below | HTTP 200 and five finite predictions, each within its returned interval. |
| Ubuntu 24.04 x64 | Backend test suite in the GitHub Actions matrix. Ubuntu package `libomp-18-dev` provides the `libiomp5.so` library required by MKL. | The runner result will be available after the first CI run. [Ubuntu package file list](https://packages.ubuntu.com/noble/amd64/libomp-18-dev/filelist) |

With a `KitchenStaff` token and at least 60 days of history for the selected scenario, the request explicitly exercises the SSA model:

```http
GET /api/v1/menu/forecast?source=synthetic&scenario=realistic&model=ssa&days=5
Authorization: Bearer <token>
```

The integration test fixes the date and checks `selectedModel`, the prediction count, finite values, and interval bounds. Numeric predictions may differ between the managed ARM64 implementation and SSA on x64.

## Reproduction and CI

Run these backend commands from the repository root:

```sh
dotnet restore CampusCanteen/CampusCanteen.sln
dotnet build CampusCanteen/CampusCanteen.sln -c Release --no-restore
dotnet test CampusCanteen/CampusCanteen.Api.Tests -c Release --no-build
dotnet test CampusCanteen/CampusCanteen.Api.Tests -c Release --no-build --filter "FullyQualifiedName~Forecast|FullyQualifiedName~PersistenceMigrationTests"
```

The workflow builds all three .NET projects and runs the backend suite on Windows and Ubuntu, each on x64 and ARM64. The frontend job uses Node.js 24 on Ubuntu, installs dependencies with `npm ci` from `CampusCanteen/CampusCanteen.Web`, and runs `npm run build` for TypeScript and Vite. The workflow runs on pushes, pull requests, and manual dispatches. [GitHub Actions workflow](../../.github/workflows/ci.yml)

A clean dependency install from the lockfile and a production build also passed locally on Windows with Node.js 26.13.0 and Vite 6.4.6. Coverlet generated a Cobertura report for the two tests in `ResultValidationTests`.
