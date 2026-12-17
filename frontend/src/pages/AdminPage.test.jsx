import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { categoriesApi, lookupsApi, usersApi } from '../api/client'
import { AuthContext } from '../auth/AuthContext'
import AdminPage from './AdminPage'

const open = () =>
  render(
    <AuthContext.Provider value={{ user: { id: 1 } }}>
      <AdminPage />
    </AuthContext.Provider>,
  )

describe('AdminPage', () => {
  beforeEach(() => {
    vi.spyOn(usersApi, 'manage').mockResolvedValue([
      { id: 1, fullName: 'Ada', email: 'ada@example.com', role: 'Admin' },
      { id: 2, fullName: 'Sam', email: 'sam@example.com', role: 'User' },
    ])
    vi.spyOn(lookupsApi, 'categories').mockResolvedValue([{ id: 1, name: 'Work' }])
  })
  afterEach(() => {
    cleanup()
    vi.restoreAllMocks()
  })

  it('changes another role but not your own', async () => {
    const change = vi.spyOn(usersApi, 'changeRole').mockResolvedValue({})
    open()

    expect((await screen.findByLabelText('Role of Ada')).disabled).toBe(true)
    fireEvent.change(screen.getByLabelText('Role of Sam'), { target: { value: 'Admin' } })

    await waitFor(() => expect(change).toHaveBeenCalledWith(2, 'Admin'))
  })

  it('adds a category and shows why it failed', async () => {
    const create = vi
      .spyOn(categoriesApi, 'create')
      .mockRejectedValue(new Error('A category with this name already exists.'))
    open()
    await screen.findByText('Work')

    fireEvent.change(screen.getByLabelText('New category'), { target: { value: 'work' } })
    fireEvent.click(screen.getByText('Add'))

    expect((await screen.findByRole('alert')).textContent).toContain('already exists')
    expect(create).toHaveBeenCalledWith({ name: 'work' })
  })
})
