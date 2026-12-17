import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { lookupsApi, tasksApi } from '../api/client'
import TaskListPage from './TaskListPage'

const task = { id: 7, title: 'Fix login', status: 'InProgress', priority: 'High', dueDate: null, assigneeName: 'Sam Lee' }

const open = (path = '/tasks') =>
  render(
    <MemoryRouter initialEntries={[path]}>
      <TaskListPage />
    </MemoryRouter>,
  )

describe('TaskListPage', () => {
  beforeEach(() => {
    vi.spyOn(lookupsApi, 'users').mockResolvedValue([])
    vi.spyOn(lookupsApi, 'categories').mockResolvedValue([])
  })
  afterEach(() => {
    cleanup()
    vi.restoreAllMocks()
  })

  it('lists tasks with a link to each', async () => {
    vi.spyOn(tasksApi, 'list').mockResolvedValue({ items: [task], total: 1 })
    open()

    expect((await screen.findByText('Fix login')).getAttribute('href')).toBe('/tasks/7')
    expect(screen.getByRole('cell', { name: 'In progress' })).toBeTruthy()
  })

  it('asks the server again when a filter changes, from the first page', async () => {
    const list = vi.spyOn(tasksApi, 'list').mockResolvedValue({ items: [task], total: 25 })
    open('/tasks?page=2')
    await screen.findByText('Page 2 of 3')

    fireEvent.change(screen.getByLabelText('Status'), { target: { value: 'Pending' } })

    await waitFor(() => expect(list).toHaveBeenLastCalledWith({ status: 'Pending', pageSize: 10 }))
  })

  it('says when nothing matches', async () => {
    vi.spyOn(tasksApi, 'list').mockResolvedValue({ items: [], total: 0 })
    open('/tasks?search=zzz')

    expect(await screen.findByText('No tasks match these filters.')).toBeTruthy()
  })
})
