import { act, cleanup, renderHook } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { clearSession, saveSession } from '../auth/session'
import { useTaskUpdates } from './useTaskUpdates'

const hub = vi.hoisted(() => ({ handlers: {}, start: null, stop: null }))

vi.mock('@microsoft/signalr', () => ({
  LogLevel: {},
  HubConnectionBuilder: class {
    withUrl() { return this }
    withAutomaticReconnect() { return this }
    configureLogging() { return this }
    build() {
      return {
        on: (name, handler) => (hub.handlers[name] = handler),
        onreconnected: (handler) => (hub.handlers.reconnected = handler),
        start: hub.start,
        stop: hub.stop,
      }
    }
  },
}))

describe('useTaskUpdates', () => {
  beforeEach(() => {
    hub.handlers = {}
    hub.start = vi.fn().mockResolvedValue()
    hub.stop = vi.fn()
  })
  afterEach(() => {
    cleanup()
    clearSession()
  })

  it('counts changes and reconnections, and disconnects when unused', async () => {
    saveSession({ token: 'abc', expiresAt: new Date(Date.now() + 60_000).toISOString(), userId: 1 })
    const { result, unmount } = renderHook(() => useTaskUpdates())

    act(() => hub.handlers.tasksChanged())
    act(() => hub.handlers.reconnected())
    expect(result.current).toBe(2)

    unmount()
    await vi.waitFor(() => expect(hub.stop).toHaveBeenCalled())
  })

  it('does not connect without a session', () => {
    renderHook(() => useTaskUpdates())

    expect(hub.start).not.toHaveBeenCalled()
  })
})
