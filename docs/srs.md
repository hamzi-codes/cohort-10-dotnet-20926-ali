# Software Requirements Specification

**Product:** Task Management Tool · **Version:** 1.0 · **Due:** 11 January 2027

## 1. Introduction

### 1.1 Purpose
A web application in which users create, assign and track tasks. This document defines what it must do.

### 1.2 Scope
Accounts with two roles, task management with priorities, categories and due dates, a dashboard,
activity logging and error handling. Email notifications, file attachments and mobile apps are out of scope.

### 1.3 Technology constraints
ASP.NET Core, React.js, Entity Framework Core, SQL Server, Serilog, xUnit, SonarQube, Git.

## 2. Users

| Role | Description |
|------|-------------|
| User | Manages the tasks they created or were assigned |
| Admin | Manages all tasks, categories and user roles |

New accounts are always `User`.

## 3. Functional requirements

| ID | Requirement | Priority |
|----|-------------|----------|
| FR-01 | A visitor can register with full name, email and password (8+ characters). Email is unique. | Must |
| FR-02 | A registered user can log in and is taken to the dashboard. | Must |
| FR-03 | A user can log out. An expired session is signed out automatically. | Must |
| FR-04 | Access is restricted by role (see [permissions](design.md#permissions)). | Must |
| FR-05 | A user can create a task. | Must |
| FR-06 | A user can list the tasks visible to them. | Must |
| FR-07 | A user can open a task and see all its details. | Must |
| FR-08 | A permitted user can edit a task. | Must |
| FR-09 | A permitted user can delete a task, after confirming. | Must |
| FR-10 | A task can be assigned to a registered user. | Must |
| FR-11 | A task has a priority (Low, Medium, High), an optional category and an optional due date. | Must |
| FR-12 | A task has a status: Pending, InProgress or Completed. | Must |
| FR-13 | The dashboard shows task counts by status: own tasks for a User, all tasks for an Admin. | Must |
| FR-14 | A user can view their profile. | Must |
| FR-15 | The task list can be searched, filtered (status, priority, category, assignee) and paged. | Should |
| FR-16 | An Admin can add, rename and delete categories. | Should |
| FR-17 | An Admin can change another user's role. | Should |
| FR-18 | Important events, errors and user actions are logged with Serilog. | Must |
| FR-19 | Errors are handled centrally and return a clear message. | Must |
| FR-20 | Tasks can be exported to and imported from a CSV file. | Could |
| FR-21 | Task changes appear live in other open browsers (SignalR). | Could |

## 4. Non-functional requirements

| ID | Requirement |
|----|-------------|
| NFR-01 | Security: passwords are stored hashed; tokens expire after 60 minutes; no secrets in the repository. |
| NFR-02 | Security: repeated sign-in attempts are rate limited. |
| NFR-03 | Privacy: a user cannot learn that a task they may not see exists. |
| NFR-04 | Performance: task lists are paged, at most 100 items per request. |
| NFR-05 | Usability: screens work from 360 px wide; every form field has a label. |
| NFR-06 | Maintainability: layered design; analysed with SonarQube; reviewed by CodeRabbit. |
| NFR-07 | Testability: xUnit tests cover controllers, services and data access. |

## 5. External interfaces
- Browser UI: see [wireframes](wireframes.md).
- REST API with JSON, errors as RFC 7807 `problem+json`: see [design](design.md#api).

## 6. Assumptions and limitations
- One SQL Server database.
- Tokens are not revoked on logout; a copied token stays valid until it expires.
- Registration tells the caller when an email is already in use.
