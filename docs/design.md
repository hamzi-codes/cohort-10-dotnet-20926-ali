# Design

## Architecture

```mermaid
flowchart LR
  UI[React SPA] -- JSON + JWT --> C[Controllers]
  C --> S[Services]
  S --> E[EF Core DbContext]
  E --> DB[(SQL Server)]
  C -. errors .-> M[Exception middleware]
  M --> L[Serilog]
  S --> L
```

Controllers handle HTTP, services hold the rules, EF Core is the data access layer.

## Data model

```mermaid
erDiagram
  USER ||--o{ TASK : creates
  USER |o--o{ TASK : "is assigned"
  CATEGORY |o--o{ TASK : groups
  USER {
    int Id PK
    string FullName
    string Email UK
    string PasswordHash
    string Role
    datetime CreatedAt
  }
  TASK {
    int Id PK
    string Title
    string Description
    string Priority
    string Status
    date DueDate
    int CategoryId FK
    int AssigneeId FK
    int CreatedById FK
    datetime CreatedAt
    datetime UpdatedAt
  }
  CATEGORY {
    int Id PK
    string Name UK
    string Description
  }
```

Deleting a category leaves its tasks without a category.

## Permissions

| Action | User | Admin |
|--------|------|-------|
| See a task | created or assigned | all |
| Create a task and assign it | yes | yes |
| Edit all fields, reassign | tasks they created | all |
| Change status | created or assigned | all |
| Delete | tasks they created | all |
| Manage categories | no | yes |
| Change user roles | no | yes, not their own |

A task the caller may not see returns `404`. A visible task they may not change returns `403`.

## API

All routes except register, login and health need a bearer token.

| Method | Route | Purpose | Sprint |
|--------|-------|---------|--------|
| GET | `/health` | Health check | 0 |
| POST | `/api/auth/register` | Create account | 0 |
| POST | `/api/auth/login` | Log in | 0 |
| GET | `/api/tasks/summary` | Dashboard counts | 0 |
| GET | `/api/tasks` | List tasks (filters and paging from sprint 2) | 0, 2 |
| GET | `/api/tasks/{id}` | Task detail | 1 |
| POST | `/api/tasks` | Create | 1 |
| PUT | `/api/tasks/{id}` | Update | 1 |
| PATCH | `/api/tasks/{id}/status` | Change status | 1 |
| DELETE | `/api/tasks/{id}` | Delete | 1 |
| GET | `/api/users` | People a task can be assigned to | 1 |
| GET | `/api/categories` | Categories | 1 |
| GET | `/api/users/me` | Profile | 3 |
| GET | `/api/users/manage` | Users with roles (Admin) | 3 |
| PUT | `/api/users/{id}/role` | Change role (Admin) | 3 |
| POST, PUT, DELETE | `/api/categories` | Manage categories (Admin) | 3 |
| GET | `/api/tasks/export` | Download tasks as CSV; same filters as the list | 5 |
| POST | `/api/tasks/import` | Upload a CSV file (form field `file`) | 5 |
| WebSocket | `/hubs/tasks` | SignalR: announces `tasksChanged` | 5 |

## Cross-cutting

- **Authentication:** JWT signed with HMAC SHA-256; the key comes from user secrets or `Jwt__Key`.
- **First admin:** created at startup from `Admin:Email` and `Admin:Password`, if set.
- **Rate limit:** 10 sign-in calls per minute per address, then `429`.
- **Errors:** one middleware maps `AppException` types to 400, 401, 403, 404 and 409; anything else is 500 without details outside Development.
- **CSV:** columns Title, Description, Priority, Status, DueDate, Category, Assignee. Only Title is required. Up to 500 rows and 1 MB. Valid rows are saved; the others are reported with their row number. Cells that a spreadsheet would run as formulas are prefixed with an apostrophe.
- **Live updates:** after a change, the server sends `tasksChanged` to the creator, the assignees and admins. The message holds no data; browsers reload through the API, so permissions apply. The hub accepts the token in the query string, which request logs leave out.
- **Logging:** Serilog to console and a daily file through an async sink; one line per request plus named events (register, login, task changes).
