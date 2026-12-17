import { useEffect, useState } from 'react'
import { connectTaskUpdates } from './live'

/** A number that grows when tasks change; put it in an effect's dependencies to reload. */
export function useTaskUpdates() {
  const [version, setVersion] = useState(0)
  useEffect(() => connectTaskUpdates(() => setVersion((v) => v + 1)), [])
  return version
}
