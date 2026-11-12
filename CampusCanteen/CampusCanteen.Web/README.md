# CampusCanteen Web

Starter project for the student frontend, built with React, TypeScript, and Vite.

## Run locally

Install Node.js (npm is included), then run these commands from this folder:

```powershell
npm install
npm run dev
```

Open the local URL printed by Vite. Run `npm run build` to type-check and create
a production build.

The development server proxies `/api` requests to `http://localhost:5045`.
Override the target in `.env.local` using `CAMPUSCANTEEN_API_TARGET` if needed.
The menu, item details, stock, order cutoff, and pickup windows are read from
the API. Student registration and login use the API; the access token is kept
in the current browser session and sent as a Bearer token when placing orders.
Email verification/OTP delivery is not implemented by the backend. Order
placement uses the authenticated student's identity from the token and does
not send a `StudentId` in the request. If the order contains allergens saved
in the student's profile, the API returns the matching dishes and a
confirmation token; the student can review the warning and explicitly confirm
before the unchanged order is retried.
