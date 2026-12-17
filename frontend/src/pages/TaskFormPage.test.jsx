import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { lookupsApi, tasksApi } from '../api/client'
import TaskFormPage from './TaskFormPage'

const open = (path) =>
  render(
    <MemoryRouter initialEntries={[path]}>
      <Routes>
        <Route path="/tasks" element={<p>Task list</p>} />
        <Route path="/tasks/new" element={<TaskFormPage />} />
        <Route path="/tasks/:id/edit" element={<TaskFormPage />} />
      </Routes>
    </MemoryRouter>,
  )

const type = (label, value) => fireEvent.change(screen.getByLabelText(label), { target: { value } })

describe('TaskFormPage', () => {
  beforeEach(() => {
    vi.spyOn(lookupsApi, 'users').mockResolvedValue([{ id: 2, fullName: 'Sam Lee' }])
    vi.spyOn(lookupsApi, 'categories').mockResolvedValue([{ id: 1, name: 'Work' }])
  })
  afterEach(() => {
    cleanup()
    vi.restoreAllMocks()
  })

  it('creates a task with the chosen values', async () => {
    const create = vi.spyOn(tasksApi, 'create').mockResolvedValue({})
    open('/tasks/new')

    await screen.findByLabelText('Title')
    type('Title', 'Write report')
    type('Assignee', '2')
    type('Due date', '2027-01-11')
    fireEvent.click(screen.getByText('Save task'))

    await screen.findByText('Task list')
    expect(create).toHaveBeenCalledWith({
      title: 'Write report',
      description: null,
      priority: 'Medium',
      status: 'Pending',
      dueDate: '2027-01-11',
      categoryId: null,
      assigneeId: 2,
    })
  })

  it('loads the task being edited and shows a server error', async () => {
    vi.spyOn(tasksApi, 'get').mockResolvedValue({
      title: 'Old title', description: null, priority: 'High', status: 'InProgress',
      dueDate: null, categoryId: 1, assigneeId: null, canEdit: true,
    })
    const update = vi.spyOn(tasksApi, 'update').mockRejectedValue(new Error('The selected assignee does not exist.'))
    open('/tasks/7/edit')

    expect((await screen.findByLabelText('Title')).value).toBe('Old title')
    fireEvent.click(screen.getByText('Save task'))

    await waitFor(() => expect(screen.getByRole('alert').textContent).toContain('assignee'))
    expect(update).toHaveBeenCalledWith('7', expect.objectContaining({ categoryId: 1, priority: 'High' }))
  })

  it('refuses to edit a task the user does not own', async () => {
    vi.spyOn(tasksApi, 'get').mockResolvedValue({ title: 'Theirs', canEdit: false })
    open('/tasks/7/edit')

    expect((await screen.findByRole('alert')).textContent).toContain('Only the task creator')
    expect(screen.queryByText('Save task')).toBeNull()
  })
})
