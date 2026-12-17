import { useEffect, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { tasksApi } from '../api/client'
import { useTaskUpdates } from '../api/useTaskUpdates'
import { STATUSES, formatDay, isOverdue, statusLabel } from '../utils/format'

export default function TaskDetailPage() {
  const { id } = useParams()
  return <TaskDetail key={id} id={id} />
}

function TaskDetail({ id }) {
  const navigate = useNavigate()
  const [task, setTask] = useState(null)
  const [error, setError] = useState(null)
  const [busy, setBusy] = useState(false)
  const version = useTaskUpdates()

  useEffect(() => {
    let cancelled = false
    tasksApi
      .get(id)
      .then((data) => !cancelled && setTask(data))
      .catch((err) => {
        if (cancelled) return
        // Deleted or no longer shared: stop showing the old copy.
        if (err.status === 404) setTask(null)
        setError(err.message)
      })
    return () => {
      cancelled = true
    }
  }, [id, version])

  const run = async (action) => {
    setError(null)
    setBusy(true)
    try {
      await action()
    } catch (err) {
      setError(err.message)
    } finally {
      setBusy(false)
    }
  }

  const changeStatus = (status) => run(async () => setTask(await tasksApi.changeStatus(id, status)))

  const remove = () => {
    if (!window.confirm(`Delete "${task.title}"? This cannot be undone.`)) return
    void run(async () => {
      await tasksApi.remove(id)
      void navigate('/tasks')
    })
  }

  return (
    <section>
      <p><Link to="/tasks">‹ Back to tasks</Link></p>
      {error && <p className="error" role="alert">{error}</p>}
      {!task && !error && <p className="muted">Loading…</p>}
      {task && (
        <>
          <div className="page-head">
            <h1>{task.title}</h1>
            {task.canEdit && (
              <div className="actions">
                <Link className="button" to={`/tasks/${id}/edit`}>Edit</Link>
                <button type="button" className="danger" disabled={busy} onClick={remove}>Delete</button>
              </div>
            )}
          </div>
          <dl className="card profile">
            <dt>Status</dt>
            <dd>
              <select aria-label="Status" value={task.status} disabled={busy} onChange={(e) => changeStatus(e.target.value)}>
                {STATUSES.map((s) => <option key={s} value={s}>{statusLabel(s)}</option>)}
              </select>
            </dd>
            <dt>Priority</dt>
            <dd>{task.priority}</dd>
            <dt>Category</dt>
            <dd>{task.categoryName ?? '—'}</dd>
            <dt>Due date</dt>
            <dd className={isOverdue(task) ? 'error' : undefined}>
              {formatDay(task.dueDate)}{isOverdue(task) && ' (overdue)'}
            </dd>
            <dt>Assignee</dt>
            <dd>{task.assigneeName ?? '—'}</dd>
            <dt>Created by</dt>
            <dd>{task.createdByName}</dd>
            <dt>Last updated</dt>
            <dd>{new Date(task.updatedAt ?? task.createdAt).toLocaleString()}</dd>
            <dt>Description</dt>
            <dd className="details">{task.description ?? '—'}</dd>
          </dl>
        </>
      )}
    </section>
  )
}
