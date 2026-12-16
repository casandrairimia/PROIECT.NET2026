# PROIECT.NET2026 - CampusCanteen

The API, backend tests and synthetic demand generator require the .NET 11 SDK selected by `global.json`. See the [migration comparison and compatibility checks](CampusCanteen/docs/dotnet-11.md).

## Run the API and import Postman tests
From the repository root, run `dotnet run --project CampusCanteen\CampusCanteen.Api\CampusCanteen.Api.csproj --launch-profile http` (API base URL: `http://localhost:5045`).
In Postman, import `CampusCanteen\Postman\CampusCanteen.postman_collection.json` and run the collection against the running API.
The collection includes at least three tested requests for each of the 10 menu-item and daily-menu CRUD slices. The API stores data in SQLite and applies pending EF Core migrations at startup.

## Daily menu catalog v2

`GET /api/v2/daily-menus/{id}/items` returns a paginated catalog with dish details, image URL, allergens, ingredients, and the menu entry's initial and available stock. Each item includes `id` (the dish ID) and `entryId` (the daily menu entry ID used as `dailyMenuEntryId` when placing an order).

Query parameters:

- `page`: page number, default `1`.
- `pageSize`: items per page, default `20`, maximum `100`.
- `search`: case- and diacritic-insensitive substring search in the dish name.
- `availableOnly=true`: return only dishes with available stock greater than zero.
- `excludeAllergen`: repeatable; exclude dishes containing any supplied allergen, ignoring case and diacritics.

Example: `/api/v2/daily-menus/{id}/items?page=1&pageSize=20&search=supa&availableOnly=true&excludeAllergen=gluten&excludeAllergen=lapte`.

Valid empty pages return `200` with an empty `items` list. An unknown menu returns `404`; invalid query values return `400`. The SQLite query joins menu entries and dishes, filters allergens from the existing JSON arrays, and reads the count and page with a fixed number of SQL statements, avoiding one request per dish.

Search and allergen comparisons normalize Unicode text on both stored values and filters, so `snitel` matches `șnițel` and `TELINA` excludes `țelină`. Page offsets use 64-bit arithmetic, so large valid page numbers return an empty page instead of wrapping around.

`imageUrl` is optional when creating or updating a dish. Non-empty values must be absolute HTTP or HTTPS URLs up to 2048 characters. The `AddMenuItemImageUrl` migration adds a nullable column, preserving existing dishes.

In the local comparison test with 100 dishes, reading each dish separately took 101 HTTP requests and 966.2 ms; the catalog took one request and 85.2 ms. These are local test measurements, not a production performance guarantee. Run the comparison with `dotnet test CampusCanteen/CampusCanteen.Api.Tests/CampusCanteen.Api.Tests.csproj --filter "FullyQualifiedName~Given_LargeMenu_When_ComparingCatalogRequests" --logger "console;verbosity=detailed"`.

## Local email notifications and OTP testing

Order notification emails go to verified student accounts when the profile's
order-notification preference is enabled. OTP and order notification emails use
the same configured sender. In Development, when `Email__Host` is not
configured, OTP messages are written to the API console instead of being sent.
To inspect emails in a local inbox, use Mailpit; its default SMTP port is `1025`
and its web inbox is at `http://localhost:8025`.

With Docker Desktop running, start Mailpit:

```powershell
docker run --rm -d --name mailpit -p 8025:8025 -p 1025:1025 axllent/mailpit
```

Create the git-ignored file `CampusCanteen\CampusCanteen.Api\.env` with these local SMTP settings:

```dotenv
Email__Host=localhost
Email__Port=1025
Email__EnableSsl=false
Email__From=no-reply@campuscanteen.local
```

Start the API with its project folder as the working directory so `DotNetEnv` loads that `.env` file:

```powershell
Set-Location CampusCanteen\CampusCanteen.Api
dotnet run --launch-profile http
```

Register or log in, then open `http://localhost:8025` to read the OTP. A verified
student can also place or update an order to test order notifications. Mailpit
captures local messages; it does not deliver them to the recipient's real
mailbox. If the API is configured for Mailpit while Mailpit is stopped, SMTP
sending fails and order notifications remain queued for retry.

Seeded admin and kitchen-staff accounts are optional. Configure both email and password settings for each account, or leave both unset. Seeded passwords must be 12–128 characters and contain an uppercase letter and a special character. For kitchen staff, use `Kitchen__Accounts__0__Email` and `Kitchen__Accounts__0__Password`; further entries use indexes `1`, `2`, and so on. For the canteen admin, use `Admin__Email` and `Admin__Password`. Store these local credentials in the ignored API `.env` file; do not commit them.

## Run the web frontend
Install Node.js (npm is included), then run these commands from the repository root:

```powershell
Set-Location CampusCanteen\CampusCanteen.Web
npm install
npm run dev
```

Open the local URL printed by Vite. The frontend is a React/Vite client that calls the API through the `/api` development proxy.

## Run unit tests and generate coverage
1. From the repository root, run all tests: `dotnet test CampusCanteen\CampusCanteen.Api.Tests\CampusCanteen.Api.Tests.csproj`.
2. Collect unit-test coverage: `dotnet test CampusCanteen\CampusCanteen.Api.Tests\CampusCanteen.Api.Tests.csproj --collect:"XPlat Code Coverage" --results-directory CampusCanteen\TestResults\unit-coverage --filter "(FullyQualifiedName~CampusCanteen.Api.Tests.Domain.|FullyQualifiedName~CampusCanteen.Api.Tests.Features.MenuItems.|FullyQualifiedName~CampusCanteen.Api.Tests.Features.DailyMenus.)&FullyQualifiedName!~ResultValidationTests"`.
3. Install ReportGenerator once: `dotnet tool install --global dotnet-reportgenerator-globaltool --version 5.5.12`.
4. Generate the domain/handler HTML report: `reportgenerator "-reports:CampusCanteen\TestResults\unit-coverage\**\coverage.cobertura.xml" "-targetdir:CampusCanteen\coverage" "-reporttypes:Html" "-classfilters:+CampusCanteen.Api.Domain.*;+CampusCanteen.Api.Features.*Handler"`.
5. Open `CampusCanteen\coverage\index.html` in a browser to view the report.

## Integration Testing

The integration tests verify the API endpoints by sending real HTTP requests through WebApplicationFactory<Program>. Each test uses its own in-memory SQLite database, so tests do not share database state.

The tests cover the MenuItems and DailyMenus endpoints. They check successful requests and expected failures by asserting the HTTP status code, response body, and resulting database state.

Run all integration tests from the repository root:

powershell
dotnet test CampusCanteen/CampusCanteen.Api.Tests/CampusCanteen.Api.Tests.csproj --filter "FullyQualifiedName~CampusCanteen.Api.Tests.IntegrationTests"


Run only the MenuItems integration tests:

powershell
dotnet test CampusCanteen/CampusCanteen.Api.Tests/CampusCanteen.Api.Tests.csproj --filter "FullyQualifiedName~CampusCanteen.Api.Tests.IntegrationTests.MenuItems"


Run only the DailyMenus integration tests:

powershell
dotnet test CampusCanteen/CampusCanteen.Api.Tests/CampusCanteen.Api.Tests.csproj --filter "FullyQualifiedName~CampusCanteen.Api.Tests.IntegrationTests.DailyMenus"


The integration tests are located in CampusCanteen/CampusCanteen.Api.Tests/IntegrationTests/.
## Our team
- Craciun Alexandra-Nicoleta
- Hisie Raul-Ionut
- Irimia Maria-Casandra
- Rosu Diana-Petronela
- Zvinca Bianca

# Project Overview

CampusCanteen is a university canteen management application designed to simplify lunch pre-orders, manage daily menus, track available portions, organize pickup windows, and help kitchen staff estimate future food demand using AI.

The application will support three main user roles:

- Student: Browses menus, manages preferences, places and cancels orders, and tracks order statuses.

- Canteen Admin: Manages dishes, daily menus, available stock, pickup capacity, and reports.

- Kitchen Staff / Cook: Manages order pickups, tracks uncollected orders, and uses AI demand forecasts to plan food preparation.

Our goal is to develop a reliable, maintainable, and well-tested application that satisfies the Product Backlog and follows the project's technical requirements.

### Development Methodology

We will follow an Agile development approach, organizing the project into short, iterative sprints.

Each sprint will include:

- Sprint Planning: Select user stories from the Product Backlog and divide them into implementation tasks.

- Development: Implement the selected functionality using the agreed architecture and coding conventions.

- Testing: Write and execute tests for the implemented features.

- Code Review: Review each other's code before merging changes.

- Sprint Review: Demonstrate the completed functionality.

We will use GitHub to manage source code, track issues, review pull requests, and monitor progress.

A user story will be considered complete only when it satisfies the team's Definition of Done.

### Technology Stack

| Component | Technology |
|---|---|
| Backend | .NET 11 Minimal APIs |
| Language | C# |
| Architecture | Vertical Slices, CQRS |
| Data Access | Entity Framework Core |
| Database | SQLite |
| Design Patterns | Repository, Unit of Work |
| Error Handling | Result<T> |
| Time Management | TimeProvider |
| Unit Testing | xUnit |
| API Testing | Postman |
| AI / Machine Learning | ML.NET |
| Version Control | Git and GitHub |


## 5. Team Collaboration and Responsibilities

Responsibilities will be distributed based on workload, technical complexity, and individual availability.

We propose five main responsibility areas:

| Area | Responsibilities |
|---|---|
| Domain Model and Business Logic | Domain entities, relationships, value objects, validation, and business rules |
| Repositories and Data Persistence | Repository interfaces, in-memory implementations, dependency injection, and later EF Core and SQLite integration |
| API and Vertical Slices | CRUD operations, request and response models, endpoint mapping, HTTP status codes, and CQRS handlers |
| Testing and Quality Assurance | Postman collections, unit tests, edge cases, code reviews, and integration testing |
| AI and Reporting | Daily reports, historical demand data, ML.NET forecasting, model evaluation, and fallback handling |

Each team member will be responsible for:

- Completing assigned tasks within the sprint.
- Communicating progress and blockers.
- Writing readable and maintainable code.
- Testing their implemented functionality.
- Reviewing other team members' contributions.
- Keeping relevant documentation up to date.

Responsibilities may change between sprints depending on the requirements and workload.

# PRODUCT BACKLOG

## Profile and preferences

- As a student, I want to be able to create a profile so that my information and preferences are saved.
- As a student, I want to be able to set my culinary preferences in my profile (for example favorite dishes or ingredients, and dietary preferences) so that the app knows what I like.
- As a student, I want to be able to edit my culinary preferences at any time so that they stay up to date.
- As a student, I want to be notified when a dish matching my preferences appears in the daily menu so that I don't miss it.
- As a student, I want to be able to turn notifications on or off so that I control which messages I receive.
- As a student, I want to view my past orders so that I can easily remember what I previously ordered.
- As a student, I want to reorder dishes from a previous order, if they are available in today's menu, so that I can save time.

## Menu and orders

- As a canteen admin, I want to be able to create menu items so that I can reuse them in daily menus.
- As a canteen admin, I want to be able to publish the daily menu with the portion stock for each dish so that students know what they can order.
- As a canteen admin, I want to be able to update the published menu so that I can correct it if the kitchen prepares more or fewer portions or if there are new products available.
- As a canteen admin, I want to be able to set the maximum number of orders per 15-minute pickup window so that the pickup area doesn't get overcrowded.
- As a canteen admin, I want the system to prevent multiple students from ordering the same last available portion so that the stock never becomes negative.
- As a student, I want to be able to view the daily menu with the remaining portions so that I can choose my lunch.
- As a student, I want to be able to see which pickup windows are still available so that I can choose a time that fits my schedule.
- As a student, I want to be informed clearly when a dish is sold out or the order cut-off has passed so that I understand why my order was rejected.
- As a student, I want to be able to cancel my order until 10:00.
- As a student, I want to be able to see my orders and their status so that I know what to pick up and when.
- As a student, I want to see the price, ingredients and allergens of each dish so that I can make an informed choice.

## Pickup and reporting

- As kitchen staff, I want to be able to see the list of orders for a pickup window so that I can prepare and hand them out in the right order.
- As kitchen staff, I want to be able to mark an order as picked up so that order statuses stay accurate.
- As kitchen staff, I want to be able to mark uncollected orders as no-show so that the data reflects real demand.
- As a canteen admin, I want to be able to see a daily report of portions sold per dish so that I can track sales.


## AI demand forecast

- As a cook, I want to be able to see a demand forecast for the next 5 working days so that I can prepare the right number of portions.
- As a cook, I want the forecast to show a confidence interval so that I know how reliable the estimate is.
- As a cook, I want to still receive a clear response when the forecast model is unavailable so that I'm not blocked.

# DEFINITION OF DONE (DoD)

A user story is considered **Done** when all the following criteria are met:

### 1. Implementation

- The functionality is fully implemented according to the user story and its acceptance criteria.
- The code follows the project's architecture and coding conventions.
- The functionality is integrated with the existing application.
- The application builds and runs without errors.

### 2. Business Rules

- All relevant business rules are correctly enforced.
- Orders cannot be placed or cancelled after the 10:00 cut-off.
- The available portion stock never becomes negative, even when multiple students place orders simultaneously.
- Each 15-minute pickup window respects its maximum order capacity.
- Order statuses are updated correctly (Placed, Cancelled, PickedUp, NoShow).
- Cancelled orders correctly restore the reserved portions.

### 3. Testing

- Unit tests are written for the relevant business logic.
- API endpoints are tested using Postman.
- Both successful and unsuccessful scenarios are tested.
- Edge cases, such as insufficient stock, invalid orders and unavailable pickup windows, are handled correctly.
- All relevant tests pass.

### 4. Data and API

- Data is correctly stored and retrieved using SQLite.
- API endpoints return appropriate HTTP status codes and meaningful error messages.
- Invalid input is properly validated.
- Database changes do not break existing functionality.

### 5. AI Demand Forecast

- The forecasting functionality returns predictions for the next 5 working days.
- Forecast results include confidence intervals.
- The application handles an unavailable forecasting model without crashing.
- The forecasting model is evaluated against historical demand data and a simple baseline.

### 6. Code Quality and Review

- The code is readable, organized and follows consistent naming conventions.
- No unnecessary or commented-out code remains.
- The implementation is reviewed by at least one other team member.
- Any issues identified during review are resolved.
- The changes are merged into the main branch without conflicts.

### 7. Documentation
- New or modified API endpoints are documented.
- Relevant technical or business decisions are documented.
- The README is updated when setup instructions or dependencies change.



![Diagrama use case](usecase.png)
![Diagrama claselor](diagrama%20claselor.png)

## License

This project's source code is licensed under the [MIT License](LICENSE).
Third-party dependencies and media retain their respective licenses.
