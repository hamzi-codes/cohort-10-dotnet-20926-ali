import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { clearSession, getSession, saveSession } from '../auth/session'
import { apiFetch, authApi } from './client'

const reply = (status, body) =>
  new Response(JSON.stringify(body), { status, headers: { 'content-type': 'application/problem+json' } })

const signIn = () =>
  saveSession({ token: 'abc', expiresAt: new Date(Date.now() + 60_000).toISOString(), userId: 1, role: 'User' })

describe('apiFetch', () => {
  beforeEach(() => clearSession())
  afterEach(() => vi.unstubAllGlobals())

  it('sends the token of the signed-in user', async () => {
    const fetch = vi.fn().mockResolvedValue(reply(200, {}))
    vi.stubGlobal('fetch', fetch)
    signIn()

    await apiFetch('/api/tasks')

    expect(fetch.mock.calls[0][1].headers.Authorization).toBe('Bearer abc')
  })

  it('signs out when the token is rejected', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(reply(401, {})))
    signIn()

    await expect(apiFetch('/api/tasks')).rejects.toMatchObject({ status: 401 })
    expect(getSession()).toBeNull()
  })

  it('keeps the session when a login attempt fails', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(reply(401, { detail: 'Invalid email or password.' })))
    signIn()

    await expect(authApi.login('a@b.com', 'wrong')).rejects.toThrow('Invalid email or password.')
    expect(getSession()).not.toBeNull()
  })

  it('shows validation errors field by field', async () => {
    const body = { title: 'One or more validation errors occurred.', errors: { Email: ['Bad email.'] } }
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(reply(400, body)))

    await expect(apiFetch('/api/x')).rejects.toThrow('Bad email.')
  })
})
