# Wireframes

Low-fidelity layouts. They fix content and flow, not visual style.

```mermaid
flowchart LR
  Signup <--> Login --> Dashboard
  Dashboard --> List[Task list]
  List --> Detail[Task detail]
  List --> Form[New / edit task]
  Detail --> Form
  Dashboard --> Profile --> Login
```

## Log in (FR-02)
![Log in](wireframes/login.svg)

## Sign up (FR-01)
![Sign up](wireframes/signup.svg)

## Dashboard (FR-13)
![Dashboard](wireframes/dashboard.svg)

## Task list (FR-06, FR-15)
![Task list](wireframes/task-list.svg)

## Task detail (FR-07, FR-09, FR-12)
![Task detail](wireframes/task-detail.svg)

## New and edit task (FR-05, FR-08, FR-10, FR-11)
![Task form](wireframes/task-form.svg)

## Profile (FR-14, FR-03)
![Profile](wireframes/profile.svg)

## Admin (FR-16, FR-17)
![Admin](wireframes/admin.svg)
