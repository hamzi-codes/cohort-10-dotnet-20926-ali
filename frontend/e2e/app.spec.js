import { expect, test } from '@playwright/test'
import { readFile } from 'node:fs/promises'

const password = 'Passw0rd!'

test('a user signs up and manages a task from start to finish', async ({ page }) => {
  const email = `e2e-${Date.now()}@example.com`

  await page.goto('/signup')
  await page.getByLabel('Full name').fill('Eve Tester')
  await page.getByLabel('Email').fill(email)
  await page.getByLabel('Password').fill(password)
  await page.getByRole('button', { name: 'Create account' }).click()
  await expect(page.getByRole('heading', { name: 'Dashboard' })).toBeVisible()

  await page.getByRole('link', { name: 'New task', exact: true }).click()
  await page.getByLabel('Title').fill('Write the report')
  await page.getByLabel('Priority').selectOption('High')
  await page.getByLabel('Due date').fill('2020-01-31')
  await page.getByLabel('Category').selectOption({ label: 'Work' })
  await page.getByLabel('Assignee').selectOption({ label: 'Eve Tester' })
  await page.getByRole('button', { name: 'Save task' }).click()
  await expect(page.getByRole('cell', { name: /overdue/ })).toBeVisible()

  await page.getByLabel('Search').fill('nothing like this')
  await expect(page.getByText('No tasks match these filters.')).toBeVisible()
  await page.getByLabel('Search').fill('report')
  await page.getByRole('link', { name: 'Write the report' }).click()

  // The list page has a "Status" filter too, so wait for the task itself first.
  await expect(page.getByRole('heading', { name: 'Write the report' })).toBeVisible()
  await page.getByLabel('Status').selectOption('Completed')
  await expect(page.getByLabel('Status')).toHaveValue('Completed')
  await expect(page.getByText('(overdue)')).toHaveCount(0)
  await page.getByRole('link', { name: 'Dashboard' }).click()
  await page.getByRole('link', { name: /1\s*Completed/ }).click()

  await page.getByRole('link', { name: 'Write the report' }).click()
  await page.getByRole('link', { name: 'Edit' }).click()
  await page.getByLabel('Title').fill('Send the report')
  await page.getByRole('button', { name: 'Save task' }).click()
  await page.getByRole('link', { name: 'Send the report' }).click()
  page.once('dialog', (dialog) => dialog.accept())
  await page.getByRole('button', { name: 'Delete' }).click()
  await expect(page.getByText('No tasks yet.')).toBeVisible()

  await page.getByRole('link', { name: 'Profile' }).click()
  await expect(page.getByRole('main').getByText(email)).toBeVisible()
  await page.getByRole('main').getByRole('button', { name: 'Log out' }).click()
  await expect(page.getByRole('heading', { name: 'Log in' })).toBeVisible()
})

const signUp = async (page, name, email) => {
  await page.goto('/signup')
  await page.getByLabel('Full name').fill(name)
  await page.getByLabel('Email').fill(email)
  await page.getByLabel('Password').fill(password)
  await page.getByRole('button', { name: 'Create account' }).click()
  await expect(page.getByRole('heading', { name: 'Dashboard' })).toBeVisible()
}

test('an assigned task appears live, and tasks go out and in as CSV', async ({ page, browser }) => {
  const stamp = Date.now()
  const helper = await (await browser.newContext()).newPage()
  const connected = helper
    .waitForEvent('websocket', (socket) => socket.url().includes('/hubs/tasks'))
    .then((socket) => socket.waitForEvent('framereceived'))
  await signUp(helper, `Helper ${stamp}`, `helper-${stamp}@example.com`)
  await connected
  // The server registers a connection just after it answers.
  await helper.waitForTimeout(500)

  await signUp(page, `Lead ${stamp}`, `lead-${stamp}@example.com`)
  await page.getByRole('link', { name: 'New task', exact: true }).click()
  await page.getByLabel('Title').fill('Shared work')
  await page.getByLabel('Assignee').selectOption({ label: `Helper ${stamp}` })
  await page.getByRole('button', { name: 'Save task' }).click()

  // No reload on the helper's side.
  await expect(helper.getByRole('link', { name: /1\s*Pending/ })).toBeVisible()

  const download = page.waitForEvent('download')
  await page.getByRole('button', { name: 'Export CSV' }).click()
  const file = await (await download).path()
  await page.getByLabel('Import CSV').setInputFiles({
    name: 'tasks.csv',
    mimeType: 'text/csv',
    buffer: await readFile(file),
  })
  await expect(page.getByText('Imported 1 task.')).toBeVisible()
  await expect(page.getByRole('link', { name: 'Shared work' })).toHaveCount(2)
  await expect(helper.getByRole('link', { name: /2\s*Pending/ })).toBeVisible()
  await helper.context().close()
})

test('the admin adds a category', async ({ page }) => {
  test.skip(!process.env.Admin__Email, 'needs the admin account of the CI run')
  const name = `Errands ${Date.now()}`

  await page.goto('/login')
  await page.getByLabel('Email').fill(process.env.Admin__Email)
  await page.getByLabel('Password').fill(process.env.Admin__Password)
  await page.getByRole('button', { name: 'Log in' }).click()
  await page.getByRole('link', { name: 'Admin', exact: true }).click()
  await page.getByLabel('New category').fill(name)
  await page.getByRole('button', { name: 'Add' }).click()

  await expect(page.getByRole('cell', { name })).toBeVisible()
})
