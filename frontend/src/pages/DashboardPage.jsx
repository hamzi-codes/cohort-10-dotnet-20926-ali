import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { tasksApi } from '../api/client'
import { useTaskUpdates } from '../api/useTaskUpdates'
import { useAuth } from '../auth/useAuth'

export default function DashboardPage() {
  const { isAdmin } = useAuth()
  const [summary, setSummary] = useState(null)
  const [error, setError] = useState(null)
  const version = useTaskUpdates()

  useEffect(() => {
    let cancelled = false
    tasksApi
      .summary()
      .then((data) => !cancelled && setSummary(data))
      .catch((err) => !cancelled && setError(err.message))
    return () => {
      cancelled = true
    }
  }, [version])

  return (
    <section>
      <h1>Dashboard</h1>
      <p className="muted">{isAdmin ? 'Showing all tasks (admin view).' : 'Showing your tasks.'}</p>
      {error && <p className="error">{error}</p>}
      <div className="stats">
        <Stat label="Pending" value={summary?.pending} to="/tasks?status=Pending" />
        <Stat label="In progress" value={summary?.inProgress} to="/tasks?status=InProgress" />
        <Stat label="Completed" value={summary?.completed} to="/tasks?status=Completed" />
        <Stat label="Total" value={summary?.total} to="/tasks" />
      </div>
    </section>
  )
}

function Stat({ label, value, to }) {
  return (
    <Link className="stat card" to={to}>
      <span className="stat-value">{value ?? '–'}</span>
      <span className="stat-label">{label}</span>
    </Link>
  )
}
