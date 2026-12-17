import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { usersApi } from '../api/client'
import { AuthContext } from '../auth/AuthContext'
import ProfilePage from './ProfilePage'

describe('ProfilePage', () => {
  afterEach(() => {
    cleanup()
    vi.restoreAllMocks()
  })

  it('shows the user from the server and logs out', async () => {
    vi.spyOn(usersApi, 'me').mockResolvedValue({
      fullName: 'Jane Doe', email: 'jane@example.com', role: 'User', createdAt: '2026-12-17T10:00:00Z',
    })
    const logout = vi.fn()
    render(
      <AuthContext.Provider value={{ logout }}>
        <MemoryRouter initialEntries={['/profile']}>
          <Routes>
            <Route path="/profile" element={<ProfilePage />} />
            <Route path="/login" element={<p>Login screen</p>} />
          </Routes>
        </MemoryRouter>
      </AuthContext.Provider>,
    )

    await screen.findByText('jane@example.com')
    fireEvent.click(screen.getByText('Log out'))

    expect(logout).toHaveBeenCalled()
    expect(await screen.findByText('Login screen')).toBeTruthy()
  })
})
