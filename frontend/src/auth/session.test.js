import { beforeEach, describe, expect, it, vi } from 'vitest'

const response = (minutes) => ({
  token: 'abc',
  expiresAt: new Date(Date.now() + minutes * 60_000).toISOString(),
  userId: 1,
  fullName: 'Jane Doe',
  email: 'jane@example.com',
  role: 'User',
})

const load = () => import('./session')

describe('session', () => {
  beforeEach(() => {
    localStorage.clear()
    vi.resetModules()
  })

  it('restores a live session after a reload', async () => {
    ;(await load()).saveSession(response(30))
    vi.resetModules()

    expect((await load()).getSession().user.fullName).toBe('Jane Doe')
  })

  it('does not restore an expired session', async () => {
    ;(await load()).saveSession(response(-1))
    vi.resetModules()

    expect((await load()).getSession()).toBeNull()
  })

  it('ignores a damaged stored value', async () => {
    localStorage.setItem('tm_session', '{not json')

    expect((await load()).getSession()).toBeNull()
  })

  it('follows a sign-out made in another tab', async () => {
    const session = await load()
    session.saveSession(response(30))
    const listener = vi.fn()
    session.subscribe(listener)

    localStorage.removeItem('tm_session')
    window.dispatchEvent(new StorageEvent('storage', { key: 'tm_session' }))

    expect(session.getSession()).toBeNull()
    expect(listener).toHaveBeenCalled()
  })
})
