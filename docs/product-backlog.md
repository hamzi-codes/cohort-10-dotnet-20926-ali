# Product backlog

Ordered by priority. Points are relative effort.

| ID | As a… I want… | Acceptance criteria | Req. | Points | Sprint |
|----|---------------|---------------------|------|--------|--------|
| US-01 | visitor: to register | Unique email; password 8+; signed in afterwards | FR-01 | 3 | 0 |
| US-02 | user: to log in and out | Wrong password is rejected; expired session ends | FR-02, FR-03 | 3 | 0 |
| US-03 | team: a sound foundation | Layers, logging, error handling, CI | FR-18, FR-19 | 5 | 0 |
| US-04 | user: to see my task counts | Counts by status; Admin sees all | FR-13 | 2 | 0 |
| US-05 | user: to create a task | Title required; priority, category, due date | FR-05, FR-11 | 5 | 1 |
| US-06 | user: to assign a task | Pick any registered user | FR-10 | 3 | 1 |
| US-07 | user: to edit a task and its status | Permission rules enforced | FR-08, FR-12, FR-04 | 5 | 1 |
| US-08 | user: to delete a task | Confirmation; permission rules enforced | FR-09, FR-04 | 2 | 1 |
| US-09 | user: to browse tasks | List with link to each task and a New task button | FR-06 | 3 | 2 |
| US-10 | user: to find tasks | Search, four filters, paging | FR-15 | 5 | 2 |
| US-11 | user: to open a task | All fields; edit, delete, status where allowed | FR-07 | 3 | 2 |
| US-12 | user: to see my profile | Name, email, role; log out | FR-14 | 2 | 3 |
| US-13 | admin: to manage roles | Cannot change own role | FR-17 | 3 | 3 |
| US-14 | admin: to manage categories | Unique names | FR-16 | 3 | 3 |
| US-15 | owner: protected sign-in | Too many attempts return 429 | NFR-02 | 2 | 3 |
| US-16 | team: measured code quality | SonarQube analysis for C# and JavaScript | NFR-06 | 3 | 4 |
| US-17 | user: clear guides | README and user manual | — | 3 | 4 |
| US-18 | user: to export and import tasks | CSV; invalid rows reported | FR-20 | 5 | 5 |
| US-19 | user: live updates | Status changes appear without reload | FR-21 | 5 | 5 |

## Definition of done
- Acceptance criteria met and tested.
- All tests and lint pass in CI.
- CodeRabbit findings resolved or answered.
- Documents updated.
