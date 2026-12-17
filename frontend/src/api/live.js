import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr'
import { getSession } from '../auth/session'

const BASE_URL = import.meta.env.VITE_API_BASE_URL ?? ''

/** Calls onChange when tasks change on the server. Returns a function that disconnects. */
export function connectTaskUpdates(onChange) {
  if (!getSession()) return () => {}

  const connection = new HubConnectionBuilder()
    .withUrl(`${BASE_URL}/hubs/tasks`, {
      accessTokenFactory: () => getSession()?.token ?? '',
      withCredentials: false,
    })
    .withAutomaticReconnect()
    .configureLogging(LogLevel.None)
    .build()
  connection.on('tasksChanged', onChange)
  // Changes made while disconnected were missed, so reload after reconnecting.
  connection.onreconnected(onChange)
  // Live updates are a convenience: the screens work without them.
  const started = connection.start().catch(() => {})

  return () => {
    void started.then(() => connection.stop())
  }
}
