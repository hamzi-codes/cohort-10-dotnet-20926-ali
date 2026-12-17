# Task Management Tool

Cohort 10 · .NET Fullstack (.NET + ReactJS) assignment by Ali Hamza.

Users create, assign and track tasks with priorities, categories and due dates. Admins see every task and
manage categories and roles.

[User manual](docs/user-manual.md) · [Project documents](docs/README.md) · [Status](docs/STATUS.md)

![Task list](docs/images/task-list.png)

## Features
- Sign up and log in with JWT; `Admin` and `User` roles
- Create, edit, delete and assign tasks
- Search, filters and paging
- Dashboard counts and profile
- CSV export and import
- Live updates with SignalR
- Serilog logging and global error handling
- Rate limiting on sign-in

## Tech stack

| Layer | Technology |
|-------|------------|
| API | ASP.NET Core (.NET 10), Entity Framework Core 10, SQL Server, SignalR, CsvHelper, Serilog |
| Web | React 19, Vite, React Router |
| Tests | xUnit, Vitest, Testing Library, Playwright |
| Quality | SonarQube, CodeRabbit, oxlint, GitHub Actions |

## Setup

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download), SQL Server (LocalDB, Express or Developer)
and [Node.js](https://nodejs.org/) 22.12 or newer.

### 1. API

```bash
cd backend
dotnet tool restore
dotnet user-secrets set "Jwt:Key" "<at-least-32-random-characters>" --project src/TaskManagement.Api
dotnet user-secrets set "Admin:Email" "admin@example.com" --project src/TaskManagement.Api
dotnet user-secrets set "Admin:Password" "<at-least-8-characters>" --project src/TaskManagement.Api
dotnet ef database update -p src/TaskManagement.Api
dotnet run --project src/TaskManagement.Api
```

The API runs on `http://localhost:5014`. The two `Admin` settings create the first admin and are optional.

### 2. Web app

```bash
cd frontend
npm install
npm run dev
```

Open `http://localhost:5173`. Requests to `/api` and `/hubs` are forwarded to the API.

## Configuration

| Setting | Default | Purpose |
|---------|---------|---------|
| `ConnectionStrings:DefaultConnection` | LocalDB | Database |
| `Jwt:Key` | none, required | Token signing key |
| `Jwt:ExpiryMinutes` | 60 | Session length |
| `Admin:Email`, `Admin:Password` | none | First admin |
| `RateLimiting:AuthPerMinute` | 10 | Sign-in calls per address |
| `Cors:AllowedOrigins` | `http://localhost:5173` | Allowed web origins |
| `VITE_API_BASE_URL` | empty | API address for a built web app |

User secrets load only in Development. Elsewhere use environment variables, for example `Jwt__Key`.

For SQL Server Express, set the connection string to
`Server=.\SQLEXPRESS;Database=TaskManagementDb;Trusted_Connection=True;TrustServerCertificate=True`.

## Tests

```bash
cd backend && dotnet test          # unit, data access and API tests
cd frontend && npm test            # screen and client tests
cd frontend && npm run e2e         # browser tests; the API must be running
```

See the [test plan](docs/test-plan.md). GitHub Actions runs all of them on every push.

## Code quality

CI analyses C# and JavaScript with SonarQube (default "Sonar way" rules) and fails if the quality gate fails.
To analyse against your own server:

```bash
SONAR_HOST_URL=http://localhost:9000 SONAR_TOKEN=<token> bash scripts/sonar.sh
```

CodeRabbit reviews pull requests to `main` and `develop`.

## Layout

```
backend/src/TaskManagement.Api/    Controllers, Services, Data, Entities, Dtos, Auth, Hubs, Middleware
backend/tests/                     xUnit tests
frontend/src/                      pages, components, auth, api
frontend/e2e/                      browser tests
scripts/                           smoke test and analysis
docs/                              project documents
```

## API

`/openapi/v1.json` (Development) describes it; the routes are listed in the [design](docs/design.md#api).

## Git workflow
`main` holds reviewed code. Each sprint has its own branch and is merged by pull request after CI and review.

## Troubleshooting
- **"Jwt:Key" error at startup:** set the key (step 1).
- **`An Application Control policy has blocked this file`:** Windows Smart App Control is blocking your local build.
  Change it under Windows Security > App & browser control, or build in WSL.
