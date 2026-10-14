# PROIECT.NET2026 - CampusCanteen

## Our team
- Craciun Alexandra-Nicoleta
- Hisie Raul-Ionut
- Irimia Maria-Casandra
- Rosu Diana-Petronela
- Zvinca Bianca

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
  
