# User manual

Screenshots use sample data.

## Contents
- [Create an account and log in](#create-an-account-and-log-in)
- [Dashboard](#dashboard)
- [Find tasks](#find-tasks)
- [Create or edit a task](#create-or-edit-a-task)
- [Open, update and delete a task](#open-update-and-delete-a-task)
- [Export and import](#export-and-import)
- [Live updates](#live-updates)
- [Profile and log out](#profile-and-log-out)
- [Administration](#administration)
- [Messages you may see](#messages-you-may-see)

## Create an account and log in
1. Open the application and choose **Sign up**.
2. Enter your full name, email and a password of at least 8 characters.
3. Choose **Create account**. You arrive on the dashboard.

Next time, use **Log in**. You are logged out automatically after one hour.

![Sign up](images/signup.png)

## Dashboard
Shows how many of your tasks are pending, in progress and completed. Select a card to see those tasks.
Admins see the counts for everyone.

![Dashboard](images/dashboard.png)

## Find tasks
**Tasks** lists the tasks you created or were assigned. Tasks due soonest come first; late ones are marked *overdue*.

- **Search** looks in titles and descriptions.
- **Status**, **Priority**, **Category** and **Assignee** narrow the list. Filters can be combined.
- **Previous** and **Next** move between pages of 10.

![Task list](images/task-list.png)

## Create or edit a task
1. Choose **New task**.
2. Enter a title. Everything else is optional: description, priority, status, due date, category and assignee.
3. Choose **Save task**.

To edit, open a task and choose **Edit**.

![Task form](images/task-form.png)

## Open, update and delete a task
Select a title in the list to see all details.

- Change **Status** to record progress. The creator, the assignee and admins can do this.
- **Edit** and **Delete** are shown only to the creator and admins.
- Deleting asks for confirmation and cannot be undone.

![Task detail](images/task-detail.png)

## Export and import
On **Tasks**:

- **Export CSV** downloads the tasks that match the current filters.
- **Import CSV** creates tasks from a file. You become their creator.

The first line names the columns. Only **Title** is required.

```csv
Title,Description,Priority,Status,DueDate,Category,Assignee
Prepare demo,Slides and data,High,Pending,2027-01-08,Work,
```

- **Priority:** Low, Medium or High. **Status:** Pending, InProgress or Completed.
- **DueDate:** year-month-day, for example 2027-01-08.
- **Category** and **Assignee** must match an existing name.
- A file can hold 500 tasks and 1 MB. Rows with a mistake are skipped and listed; the rest are saved.

Spreadsheets may change date formats. Save as CSV and check dates before importing.

## Live updates
The dashboard, task list and task detail refresh by themselves when someone changes a task you can see.

## Profile and log out
**Profile** shows your name, email, role and joining date. **Log out** is there and in the top bar.

![Profile](images/profile.png)

## Administration
Admins have an extra **Admin** page.

- **Users:** change a role. It applies at that person's next login. You cannot change your own.
- **Categories:** add, rename or delete. Tasks in a deleted category are kept.

![Admin](images/admin.png)

## Messages you may see

| Message | What to do |
|---------|------------|
| Invalid email or password. | Check both and try again. |
| An account with this email already exists. | Log in instead. |
| Too many attempts. Wait a minute and try again. | Wait one minute. |
| Only the task creator or an admin can do this. | Ask the creator to make the change. |
| Task … was not found. | It was deleted or is not shared with you. |
