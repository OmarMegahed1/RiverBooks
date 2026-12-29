# RiverBooks Web (React + Vite)

Frontend for the [RiverBooks API](../README.md).

## Prerequisites

- Node.js 20+
- RiverBooks API running at `http://localhost:5125`
- CORS enabled in API `appsettings.Development.json` (default: `http://localhost:5173`)

## Run

```bash
npm install
npm run dev
```

Open http://localhost:5173

## Staff / admin access

Add your email to `Auth:StaffEmails` in `RiverBooks.Web/appsettings.json`, then log in. Staff users see the **Admin** link and can manage books, reports, and emails.

Default staff emails in config: `admin@riverbooks.com`, `staff@riverbooks.com`

## Environment

| Variable | Default |
|----------|---------|
| `VITE_API_BASE_URL` | `http://localhost:5125` |

## Build

```bash
npm run build
```
