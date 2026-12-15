# CampusCanteen Web

## Order notification emails

Students with a verified email address receive an email when an order is placed,
ready for pickup, cancelled, picked up, or marked as a no-show. These messages
follow the **Vreau notificări despre comenzile mele în aplicație și prin email**
profile preference; in-app notifications remain available.

Configure `Email:Host`, `Email:Port`, `Email:From` and, when required by the SMTP
server, `Email:UserName` and `Email:Password`. In development, the API can log
emails when `Email:Host` is not configured.

Starter project for the student frontend, built with React, TypeScript, and Vite.

## Run locally

Install Node.js (npm is included), then run these commands from this folder:

```powershell
npm install
npm run dev
```

Open the local URL printed by Vite. Run `npm run build` to type-check and create
a production build.

Run `npm run lint` for ESLint checks and `npm run test:e2e` for the Playwright
desktop and mobile browser tests. Install the Playwright Chromium browser first
with `npx playwright install chromium`.

CI requires at least 90% line coverage and 65% branch coverage for the API tests.
It publishes the Cobertura and HTML coverage reports, and runs frontend lint,
build and Playwright checks.

The development server proxies `/api` requests to `http://localhost:5045`.
Override the target in `.env.local` using `CAMPUSCANTEEN_API_TARGET` if needed.
The menu, item details, stock, order cutoff, and pickup windows are read from
the API. Student registration and login use the API; the access token is kept
in the current browser session and sent as a Bearer token when placing orders.
Email verification, password-reset OTPs and order notification emails use the
API's configured email sender. Order placement uses the authenticated student's
identity from the token and does not send a `StudentId` in the request. If the
order contains allergens saved in the student's profile, the API returns the
matching dishes and a confirmation token; the student can review the warning
and explicitly confirm before the unchanged order is retried.
