import { useEffect, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { lookupsApi, tasksApi } from '../api/client'

const EMPTY = { title: '', description: '', priority: 'Medium', status: 'Pending', dueDate: '', categoryId: '', assigneeId: '' }

const toForm = (task) => ({
  title: task.title,
  description: task.description ?? '',
  priority: task.priority,
  status: task.status,
  dueDate: task.dueDate ?? '',
  categoryId: task.categoryId ?? '',
  assigneeId: task.assigneeId ?? '',
})

const toRequest = (form) => ({
  ...form,
  description: form.description || null,
  dueDate: form.dueDate || null,
  categoryId: form.categoryId ? Number(form.categoryId) : null,
  assigneeId: form.assigneeId ? Number(form.assigneeId) : null,
})

/** Creates a task, or edits the one named in the URL. */
export default function TaskFormPage() {
  const { id } = useParams()
  // The key gives each task its own fresh form state.
  return <TaskForm key={id ?? 'new'} id={id} />
}

function TaskForm({ id }) {
  const navigate = useNavigate()
  const [form, setForm] = useState(EMPTY)
  const [lookups, setLookups] = useState(null)
  const [loadError, setLoadError] = useState(null)
  const [error, setError] = useState(null)
  const [saving, setSaving] = useState(false)

  useEffect(() => {
    let cancelled = false
    Promise.all([lookupsApi.users(), lookupsApi.categories(), id ? tasksApi.get(id) : null])
      .then(([users, categories, task]) => {
        if (cancelled) return
        if (task && !task.canEdit) {
          setLoadError('Only the task creator or an admin can edit this task.')
          return
        }
        if (task) setForm(toForm(task))
        setLookups({ users, categories })
      })
      .catch((err) => !cancelled && setLoadError(err.message))
    return () => {
      cancelled = true
    }
  }, [id])

  const bind = (name) => ({
    value: form[name],
    onChange: (event) => setForm((current) => ({ ...current, [name]: event.target.value })),
  })

  const handleSubmit = async (event) => {
    event.preventDefault()
    setError(null)
    setSaving(true)
    try {
      await (id ? tasksApi.update(id, toRequest(form)) : tasksApi.create(toRequest(form)))
      void navigate('/tasks')
    } catch (err) {
      setError(err.message)
      setSaving(false)
    }
  }

  return (
    <section>
      <h1>{id ? 'Edit task' : 'New task'}</h1>
      {loadError && <p className="error" role="alert">{loadError}</p>}
      {!loadError && !lookups && <p className="muted">Loading…</p>}
      {lookups && (
        <form className="card task-form" onSubmit={handleSubmit}>
          <label>
            Title
            <input required maxLength={200} {...bind('title')} />
          </label>
          <label>
            Description
            <textarea rows={4} maxLength={2000} {...bind('description')} />
          </label>
          <div className="row">
            <label>
              Priority
              <select {...bind('priority')}>
                <option value="Low">Low</option>
                <option value="Medium">Medium</option>
                <option value="High">High</option>
              </select>
            </label>
            <label>
              Status
              <select {...bind('status')}>
                <option value="Pending">Pending</option>
                <option value="InProgress">In progress</option>
                <option value="Completed">Completed</option>
              </select>
            </label>
            <label>
              Due date
              <input type="date" {...bind('dueDate')} />
            </label>
          </div>
          <div className="row">
            <label>
              Category
              <select {...bind('categoryId')}>
                <option value="">None</option>
                {lookups.categories.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
              </select>
            </label>
            <label>
              Assignee
              <select {...bind('assigneeId')}>
                <option value="">Unassigned</option>
                {lookups.users.map((u) => <option key={u.id} value={u.id}>{u.fullName}</option>)}
              </select>
            </label>
          </div>
          {error && <p className="error" role="alert">{error}</p>}
          <div className="actions">
            <button type="submit" disabled={saving}>{saving ? 'Saving…' : 'Save task'}</button>
            <Link to="/tasks">Cancel</Link>
          </div>
        </form>
      )}
    </section>
  )
}
