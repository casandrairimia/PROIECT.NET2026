# PROIECT.NET2026 - CampusCanteen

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
| Backend | .NET 10 Minimal APIs |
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

## Person 5 - run the API and Postman collection

1. From the repository root, run `dotnet run --project CampusCanteen/CampusCanteen.Api --launch-profile http -- --SeedPostmanData=true` (.NET 10 SDK required).
2. In Postman, select **Import** and open `postman/Person5.postman_collection.json`.
3. Keep `baseUrl=http://localhost:5045` and run the entire collection in order; restart the API before each new run to recreate the in-memory fixtures.

Run all automated tests with `dotnet test CampusCanteen/CampusCanteen.sln`.

### Domain decisions for this assignment

- This stage uses in-memory repositories registered as singletons; there is no EF Core, SQLite or file-backed data store yet. `InMemoryDailyMenuRepository` supplies the existing interface needed by the DELETE slice and can be coordinated with Person 4.
- `Order` owns its `OrderLine` entities. Every entity has a non-empty `Guid Id`; lines are copied into a read-only collection, have positive quantities and prices, and preserve their unit price. One line is allowed per daily menu entry.
- `DailyMenuEntryId` identifies an entry within the order's `DailyMenuId`, matching the current `DailyMenu.ReservePortions(entryId, quantity)` contract. A future PlaceOrder handler must access inventory through that aggregate.
- `PickupWindow` is an immutable record with get-only properties and an exact duration of 15 minutes. It holds interval values, not capacity counters.
- The order constructor receives `TimeProvider` and an explicit campus `TimeZoneInfo` (for example `Europe/Bucharest`). The pickup window must be on the menu date and must not start in the past. Placement and cancellation close at exactly 10:00 on that date; comparisons use an absolute deadline, including daylight-saving offsets.
- Only `Placed` orders can become `Cancelled`, `PickedUp` or `NoShow`. NoShow is allowed from the end of the pickup window. Repeated or invalid transitions leave the status and version unchanged. Order cancellation here changes domain state only; stock/capacity coordination belongs to the future CancelOrder slice, which is outside Person 5's current CRUD assignment.

### DELETE behavior

| Route | Success | Missing or malformed ID | Other domain rule |
|---|---|---|---|
| `DELETE /api/menu-items/{id}` | 204, empty body | 404 | 400 if any daily menu still references the item |
| `DELETE /api/daily-menus/{id}` | 204, empty body | 404 | Removes the menu and its owned entries, preserving catalog items |

The menu-item reference rule lives in `MenuItemDeletionPolicy`, not in the endpoint. The slices depend on repository interfaces. Error responses have a `message` field; successful DELETE responses have no JSON body. A repeated deletion returns 404.

The Postman collection contains three requests per slice with status/body assertions: an unreferenced item (204), a missing item (404), a referenced item (400), an existing menu (204), repeated menu deletion (404), and a malformed menu ID (404).

`SeedPostmanData=true` adds two synthetic dishes and one menu exclusively in **Development** so the collection can run before the team's CreateMenuItem slice is integrated. Seed data is opt-in and exists only in memory. Ordinary startup without the flag starts with empty repositories. After an Order repository is introduced, deletion policies must also account for persisted orders; none is implemented in this assignment.
