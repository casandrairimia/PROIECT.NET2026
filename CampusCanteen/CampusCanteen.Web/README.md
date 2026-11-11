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
The frontend includes login/account-creation prototypes and a menu/order
interface. The menu, item details, stock, order cutoff, and pickup windows are
read from the API. Login, OTP delivery, and order submission remain UI-only:
the authentication contract is still pending, and the current order endpoint
expects a `StudentId` from the client.
