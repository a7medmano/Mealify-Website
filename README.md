# Mealify

A restaurant landing page: chefs, a menu, a gallery, a table-booking section, a contact form and a
newsletter.

The page started as a static assignment — one `index.html` with a CSS folder and a script, and two
demo forms that validated and then said "this is not connected to a server". It is now an Angular app
with an API behind it: the menu is read from the database, and the contact form and the newsletter
store what people send.

## What is here

| Path | What it is |
| --- | --- |
| `api/` | ASP.NET Core (.NET 11) API: the menu, the contact form, the newsletter, health. |
| `web/` | Angular 22 app: the same page, built from the original design. |
| `api.Tests/` | xUnit tests for the API, run against the real app in process. |
| `index.html`, `Css/`, `image/`, `js/`, `webfonts/` | The original static page, kept for reference. The app does not use them. |

## Live

- App: https://mealify-ng.onrender.com
- API: https://mealify-api-r9qq.onrender.com (`/api/health` reports the database, not just a 200)

## Endpoints

| Method | Path | What it does |
| --- | --- | --- |
| `GET` | `/api/menu` | the dishes: slug, name, description, image, category |
| `GET` | `/api/menu/{slug}` | one dish |
| `POST` | `/api/contact` | stores a contact message; validated on the server |
| `POST` | `/api/newsletter` | stores a subscriber; a repeat address is reported, not duplicated |
| `GET` | `/api/health` | 200 with the storage line when the database answers, 503 when it does not |

Every answer carries an `X-Request-Id` header, and every failure is an RFC 9457 problem document whose
`traceId` is that same value — so a message a visitor sees ends with a reference that matches one line
in the API log.

## Run locally

```bash
# API: with no DATABASE_URL it uses SQLite, so a local run needs no database server
cd api && dotnet run

# app, on http://localhost:4200
cd web && npm ci && npm start
```

The app has no runtime configuration: it reads its API address from
`web/src/environments/environment.ts`, which points at the deployed API. Point `apiUrl` at your own
API (`http://localhost:5000` with the defaults above) to develop against it.

## Tests

```bash
dotnet test api.Tests/Mealify.Api.Tests.csproj   # API, against the real app
cd web && npx ng test --watch=false              # Angular specs
```

GitHub Actions runs both on every push (`.github/workflows/ci.yml`, with warnings as errors), plus a
check that the original page's scripts still parse.
