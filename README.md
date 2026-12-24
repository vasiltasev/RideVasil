# Ride Fixer

[![CI](https://github.com/vasiltasev/RideVasil/actions/workflows/ci.yml/badge.svg)](https://github.com/vasiltasev/RideVasil/actions/workflows/ci.yml)

Ride Fixer is a carpooling web app for travel between cities in North Macedonia. Drivers post rides
with free seats; passengers search, request a seat, chat with the people on the ride and rate each
other afterwards.

It is my diploma thesis project: an ASP.NET Core backend, a React frontend and a PostgreSQL database.

## Try it

**Live: https://ridevasil.pages.dev** (the server sleeps when nobody visits, so the first visit can take about 30 seconds)

No sign-up needed: on the login page, choose **Continue as Ana** or **Continue as Marko**. Every account can be
both a driver and a passenger.

There are made-up rides every day for the coming week on these routes, in both directions:

- Skopje ↔ Ohrid
- Skopje ↔ Bitola
- Skopje ↔ Strumica

What to try:

1. Log in as Ana, and as Marko in a private window. They share a ride from Skopje to Ohrid: write in its chat
   and watch the message arrive in the other window.
2. As Marko, accept Ana's request for his ride from Bitola to Skopje. Ana is notified right away.
3. Search one of the routes above and request a seat. The made-up drivers accept within about 15 seconds.
4. Join the waiting list of a full ride.
5. Rate the ride Ana and Marko finished yesterday.

The demo data is rebuilt every day, so feel free to change anything. You can also register your own account.

## Features

**Rides**
- Post a ride (route, departure time, seats, price, car), publish it, edit it, cancel it or complete it
- Search by route and date, with filters (driver gender, free seats, maximum price, minimum driver rating) and sorting
- Seat requests that the driver accepts or declines; passengers can cancel or leave
- A waiting list for full rides: everyone waiting is told when a seat opens up
- Ride alerts: get notified when someone posts a ride on a route you follow
- Offline passengers (people the driver takes without an account) and saved cars

**People**
- Registration with email confirmation, login, password reset by email
- Profiles with a photo, ratings and reviews after completed rides
- Blocking and reporting users
- A chat for every ride, only for the driver and accepted passengers

**Live updates**
- New chat messages and notifications arrive instantly through SignalR (with polling as a fallback)
- Automatic reminders before departure; rides finish on their own after they leave

**Admin panel**
- Dashboard with statistics, user and ride management, suspensions (for a set time or until lifted)
- Reviewing reports, deleting chat messages and reviews, announcements to all users
- Several admin accounts (the first one can't be removed) and an audit log of every admin action

## Tech stack

| Part | Technology |
|---|---|
| Backend | ASP.NET Core (.NET 10), Entity Framework Core, SignalR, JWT authentication, BCrypt |
| Database | PostgreSQL |
| Frontend | React 19, Vite, React Router, Axios |
| Email | Brevo API (printed to the console when no key is set) |
| Tests | Backend: xUnit, NSubstitute, Testcontainers, coverlet. Frontend: Vitest, React Testing Library, MSW |
| CI | GitHub Actions |

## How the backend is organised

Four projects, each only using the one below it:

```
RideVasil.Web          controllers, SignalR hub, middleware, background jobs, startup (Program.cs)
    ↓
RideVasil.Services     business rules, DTOs, validation, email
    ↓
RideVasil.Repository   EF Core DbContext, migrations, one repository per aggregate
    ↓
RideVasil.Domain       entity classes and enums
```

Controllers never see database entities, only DTOs. Services report problems by throwing
`BadRequestException`, `ForbiddenException` or `NotFoundException`, which a middleware turns into
400, 403 or 404 responses.

## Running it locally

**You need:** the .NET 10 SDK, Node.js 22 and PostgreSQL.

### 1. Backend settings

Secrets are never stored in the repository. Locally they go into .NET user-secrets:

```bash
cd Backend/RideVasil.Web
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=ridevasildb;Username=postgres;Password=<your password>"
dotnet user-secrets set "Jwt:Key" "<a random string of at least 32 characters>"

# optional: the first admin account, created on startup if no admin exists
dotnet user-secrets set "Admin:Email" "<admin email>"
dotnet user-secrets set "Admin:Password" "<admin password>"

# optional: the demo accounts and rides (adds made-up users and rides to your local database)
dotnet user-secrets set "Demo:Enabled" "true"

# optional: real emails through Brevo (otherwise emails are printed to the console)
dotnet user-secrets set "Brevo:ApiKey" "<your Brevo API key>"
dotnet user-secrets set "Email:FromAddress" "<the sender address verified in Brevo>"
```

On a server, the same settings are environment variables with `__` instead of `:`,
for example `ConnectionStrings__DefaultConnection` and `Jwt__Key`.

### 2. Create the database

```bash
cd Backend
dotnet ef database update --project RideVasil.Repository --startup-project RideVasil.Web
```

The app does not migrate on startup. On first run it adds the list of cities.

### 3. Start the backend

```bash
cd Backend
dotnet run --project RideVasil.Web --launch-profile https
```

The API runs on `https://localhost:7261`, with Swagger at `https://localhost:7261/swagger`.

### 4. Start the frontend

```bash
cd Frontend
npm install
npm run dev
```

Open `http://localhost:5173`. The backend address comes from `VITE_API_URL` in `Frontend/.env.development`.
The backend only accepts requests from the addresses in `Cors:AllowedOrigins` (ports 5173 and 5174 by default).

## Tests

There are three kinds of tests.

**Unit tests** (`Backend/RideVasil.Tests`): each service on its own, with a fake database.

```bash
cd Backend
dotnet test RideVasil.Tests/RideVasil.Tests.csproj
```

- **488 unit tests** covering the business rules of every service, plus validation, email templates,
  time zones (North Macedonian summer and winter time) and the error middleware
- **93% line coverage** of the Services project
- Repositories are replaced with NSubstitute mocks, so the tests need no database and run in a few seconds
- Time comes from an injected `TimeProvider`, so tests use a fixed clock instead of the real one

**Integration tests** (`Backend/RideVasil.IntegrationTests`): real HTTP requests to the real app,
connected to a real PostgreSQL. **Docker must be running.**

```bash
cd Backend
dotnet test RideVasil.IntegrationTests/RideVasil.IntegrationTests.csproj
```

- **122 integration tests** covering every area of the app: account flows (email confirmation,
  password reset, refresh tokens, the login rate limit), authorization (401/403, suspended and closed
  accounts, forged tokens), the ride lifecycle and seat requests, ride search in real SQL, two
  passengers taking the last seat at the same moment, ratings, waiting lists, ride alerts,
  notifications, chat, blocks, saved cars, profile pictures, the admin panel, the background jobs,
  live updates through SignalR, CORS and the error format
- 94% of the controllers and 88% of the repository code (the real SQL) run during these tests
- `WebApplicationFactory` starts the app in memory; Testcontainers starts a throwaway PostgreSQL in
  Docker and removes it afterwards, so your own database is never touched
- About 2 minutes per run

**Frontend tests** (`Frontend/src/**/*.test.js(x)`): React components and pages in a simulated browser.

```bash
cd Frontend
npm test
```

- **77 tests** with Vitest and React Testing Library: the axios client (login token, quiet refresh and
  retry of an expired login, redirect to login), login, register, protected pages, ride search, my
  requests, the notification bell, the ride chat and the form validation rules
- MSW (Mock Service Worker) answers as the backend, so the app's real axios code runs without a server
- Tests check what the user sees, including which badge and button each request status number shows

Coverage report for the backend tests: add `--collect:"XPlat Code Coverage"`.

Every push to `main` runs the CI workflow (`.github/workflows/ci.yml`): it builds the backend (any
compiler warning fails the build), runs the unit tests and the integration tests, checks all packages for known
vulnerabilities, and lints, tests and builds the frontend.
