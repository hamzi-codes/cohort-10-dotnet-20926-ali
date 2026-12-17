# Test plan

## Strategy

| Level | Tool | Covers |
|-------|------|--------|
| Unit | xUnit | Services, token creation, middleware |
| Data access | xUnit + SQLite in memory | Queries and constraints |
| API | xUnit + `WebApplicationFactory` | Controllers, authentication, permissions |
| Frontend | Vitest + Testing Library | Session, API client, screens |
| End to end | Playwright | Real browser, API and SQL Server |
| Smoke | CI script | Migrations and main API paths on real SQL Server |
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
| TC-11 | Sign in and task paths on SQL Server, wildcard search | Succeeds | FR-01, FR-02, FR-13, FR-15 | `scripts/smoke-test.sh` |
| TC-12 | Create, read, update, delete a task | 201, 200, 204, then 404 | FR-05, FR-07, FR-08, FR-09 | `ApiEndpointTests`, `TaskServiceTests` |
| TC-13 | Another user opens a task; assignee deletes it | 404 / 403 | FR-04, NFR-03 | `ApiEndpointTests`, `TaskServiceTests` |
| TC-14 | Assignee changes status | Allowed; edit refused | FR-12 | `TaskServiceTests` |
| TC-15 | Bad title, priority, status, date, category or assignee | 400 | FR-11, FR-10 | `ApiEndpointTests`, `TaskServiceTests` |
| TC-16 | Fill in and save the task form; server error | Sends values; shows message | FR-05, FR-08 | `TaskFormPage.test.jsx` |
| TC-17 | Look up assignees | No email or password data | NFR-01 | `ApiEndpointTests` |
| TC-18 | Search (including `%`), each filter, a page of results | Matching tasks and total | FR-15 | `TaskServiceTests` |
| TC-19 | Page size over 100, page 0, unknown status | 400 | NFR-04 | `ApiEndpointTests` |
| TC-20 | List screen: links, filter change, empty result | Correct requests and text | FR-06, FR-15 | `TaskListPage.test.jsx` |
| TC-21 | Detail screen: status, delete with confirm, hidden actions | As permitted | FR-07, FR-09, FR-12 | `TaskDetailPage.test.jsx` |
| TC-22 | Overdue marking | Only unfinished, past-due tasks | FR-11 | `format.test.js` |
| TC-23 | View profile and log out | Own details; back to login | FR-14, FR-03 | `ApiEndpointTests`, `ProfilePage.test.jsx` |
| TC-24 | A User calls admin routes | 403 | FR-04 | `ApiEndpointTests` |
| TC-25 | Admin changes a role, also their own | Allowed / refused | FR-17 | `AdminServicesTests`, `AdminPage.test.jsx` |
| TC-26 | Add, rename, delete a category; duplicate name | Saved / 409; tasks kept | FR-16 | `ApiEndpointTests`, `AdminServicesTests` |
| TC-27 | Too many sign-in attempts | 429 | NFR-02 | `ApiEndpointTests` |
| TC-28 | First admin from configuration | Created once; no promotion | FR-04 | `AdminServicesTests` |
| TC-29 | Sign up to delete a task in a browser; admin adds a category | Succeeds | FR-01 to FR-17 | `e2e/app.spec.js` |
| TC-30 | Export with filters, and as another user | Only visible, matching tasks | FR-20, NFR-03 | `TaskTransferServiceTests` |
| TC-31 | Import valid and invalid rows | Valid saved; others reported by row | FR-20 | `TaskTransferServiceTests`, `ApiEndpointTests` |
| TC-32 | Round trip, formula text, broken or oversized file | Same data; no formulas; 400 | FR-20 | `TaskCsvTests` |
| TC-33 | Export and import buttons | Download; result shown | FR-20 | `CsvActions.test.jsx` |
| TC-34 | Change a task while others are connected | Only involved users are told | FR-21, NFR-03 | `LiveUpdateTests`, `TaskServiceTests` |
| TC-35 | Assign a task with the assignee on the dashboard | Count updates without reload | FR-21 | `e2e/app.spec.js`, `useTaskUpdates.test.jsx` |
