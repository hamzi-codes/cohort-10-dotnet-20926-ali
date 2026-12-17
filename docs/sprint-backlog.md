# Sprint backlog

| Sprint | Goal | Planned | Branch | Status |
|--------|------|---------|--------|--------|
| 0 | Foundation and review fixes | 27 Nov – 17 Dec | `feature/initial-setup` | Done |
| 1 | Task create, edit, delete, assign | 18 – 22 Dec | `feature/sprint-1-task-crud` | Done 17 Dec |
| 2 | Task list, filters, detail | 23 – 27 Dec | `feature/sprint-2-task-list` | Done 17 Dec |
| 3 | Profile and administration | 28 – 31 Dec | `feature/sprint-3-profile-admin` | Done 17 Dec |
| 4 | Quality and guides | 1 – 4 Jan | `feature/sprint-4-quality` | Done 17 Dec |
| 5 | Optional features | 5 – 8 Jan | `feature/sprint-5-extras` | Done 17 Dec |

9 – 11 January is buffer before the deadline.

## Sprint 0 — Done
Stories: US-01 to US-04.

- [x] Solution, EF Core schema, first migration
- [x] JWT register and login, dashboard counts, React shell
- [x] Serilog and global exception handling
- [x] Code review fixes (signing key, async log sink, duplicate email, session handling, enum names)
- [x] CI: tests, lint, build, SQL Server smoke test

Review: smoke test passes on SQL Server. Note: Windows Smart App Control can block local builds, so CI is the reference run.

## Sprint 1 — Done
Stories: US-05 to US-08.

- [x] Task service with permission rules
- [x] Create, read, update, status and delete endpoints
- [x] User and category lookup endpoints
- [x] Due date stored as a date (migration)
- [x] New / edit task form
- [x] Service, API and form tests

Review: delete and status buttons arrive with the detail screen in sprint 2.

## Sprint 2 — Done
Stories: US-09 to US-11.

- [x] Search, filters and paging in the API
- [x] Task list screen
- [x] Task detail screen with status change and delete
- [x] Tests

## Sprint 3 — Done
Stories: US-12 to US-15.

- [x] Profile endpoint and screen
- [x] Admin screen for roles and categories
- [x] Dashboard cards link to filtered lists
- [x] Rate limiting on sign-in
- [x] First admin from configuration
- [x] Tests

## Sprint 4 — Done
Stories: US-16, US-17.

- [x] SonarQube analysis and coverage
- [x] README, user manual
- [x] Full regression against the test plan

Review: quality gate passed with 81% coverage; reported promise warnings fixed.

## Sprint 5 — Done
Stories: US-18, US-19.

- [x] CSV export and import
- [x] SignalR updates
- [x] Tests
