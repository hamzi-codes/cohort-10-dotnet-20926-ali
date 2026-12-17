# Test plan

## Strategy

| Level | Tool | Covers |
|-------|------|--------|
| Unit | xUnit | Services, token creation, middleware |
| Data access | xUnit + SQLite in memory | Queries and constraints |
| API | xUnit + `WebApplicationFactory` | Controllers, authentication, permissions |
| Frontend | Vitest + Testing Library | Session, API client, screens |
| Smoke | CI script | Migrations and sign-in on real SQL Server |
| Static | oxlint, SonarQube, CodeRabbit | Code quality |

## Running

```bash
cd backend && dotnet test
cd frontend && npm test && npm run lint && npm run build
```

CI runs the same on every push. A change is merged only when CI is green.

## Test cases

| ID | Case | Expected | Req. | Automated in |
|----|------|----------|------|--------------|
| TC-01 | Register with valid data | 201, role User, password hashed | FR-01 | `AuthServiceTests` |
| TC-02 | Register an email twice, also concurrently | 409 | FR-01 | `ApiEndpointTests`, `AuthServiceRaceTests` |
| TC-03 | Register with invalid fields | 400 with field errors | FR-01 | `ApiEndpointTests` |
| TC-04 | Log in with right and wrong password | Token / 401 | FR-02 | `AuthServiceTests` |
| TC-05 | Restore an expired or damaged session | Signed out | FR-03 | `session.test.js` |
| TC-06 | Sign out in another tab | This tab follows | FR-03 | `session.test.js` |
| TC-07 | Call task endpoints without a token | 401 | FR-04 | `ApiEndpointTests` |
| TC-08 | List tasks as a User | Only own tasks | FR-04, FR-06 | `ApiEndpointTests` |
| TC-09 | Token contents | Role, issuer, audience, expiry | FR-04 | `JwtTokenServiceTests` |
| TC-10 | Known and unknown errors | Mapped status; no internals in production | FR-19 | `ExceptionHandlingMiddlewareTests` |
| TC-11 | Sign up, log in, load dashboard on SQL Server | Succeeds | FR-01, FR-02, FR-13 | `scripts/smoke-test.sh` |
| TC-12 | Create, read, update, delete a task | 201, 200, 204, then 404 | FR-05, FR-07, FR-08, FR-09 | `ApiEndpointTests`, `TaskServiceTests` |
| TC-13 | Another user opens a task; assignee deletes it | 404 / 403 | FR-04, NFR-03 | `ApiEndpointTests`, `TaskServiceTests` |
| TC-14 | Assignee changes status | Allowed; edit refused | FR-12 | `TaskServiceTests` |
| TC-15 | Bad title, priority, status, date, category or assignee | 400 | FR-11, FR-10 | `ApiEndpointTests`, `TaskServiceTests` |
| TC-16 | Fill in and save the task form; server error | Sends values; shows message | FR-05, FR-08 | `TaskFormPage.test.jsx` |
| TC-17 | Look up assignees | No email or password data | NFR-01 | `ApiEndpointTests` |

Cases for later sprints are added with their features.
