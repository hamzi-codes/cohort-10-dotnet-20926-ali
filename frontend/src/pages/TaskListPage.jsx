import { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { lookupsApi, tasksApi } from '../api/client'
import { useTaskUpdates } from '../api/useTaskUpdates'
import CsvActions from '../components/CsvActions'
import { PRIORITIES, STATUSES, formatDay, isOverdue, statusLabel } from '../utils/format'

const FILTERS = ['search', 'status', 'priority', 'categoryId', 'assigneeId']
const PAGE_SIZE = 10

export default function TaskListPage() {
  // Filters live in the URL, so they survive "back" and can be linked to.
  const [params, setParams] = useSearchParams()
  const [result, setResult] = useState(null)
  const [error, setError] = useState(null)
  const [lookups, setLookups] = useState({ users: [], categories: [] })
  const page = Number(params.get('page')) || 1
  const query = params.toString()
  // Both grow when the list is out of date: a change elsewhere, or an import here.
  const version = useTaskUpdates()
  const [imports, setImports] = useState(0)

  useEffect(() => {
    let cancelled = false
    Promise.all([lookupsApi.users(), lookupsApi.categories()])
      .then(([users, categories]) => !cancelled && setLookups({ users, categories }))
      .catch((err) => !cancelled && setError(err.message))
    return () => {
      cancelled = true
    }
  }, [])

  useEffect(() => {
    let cancelled = false
    // A short pause avoids one request per typed letter.
    const timer = setTimeout(() => {
      tasksApi
        .list({ ...Object.fromEntries(new URLSearchParams(query)), pageSize: PAGE_SIZE })
        .then((data) => {
          if (cancelled) return
          setResult(data)
          setError(null)
        })
        .catch((err) => !cancelled && setError(err.message))
    }, 250)
    return () => {
      cancelled = true
      clearTimeout(timer)
    }
  }, [query, version, imports])

  const change = (name, value) =>
    setParams(
      (current) => {
        const next = new URLSearchParams(current)
        if (value) next.set(name, value)
        else next.delete(name)
        if (name !== 'page') next.delete('page')
        return next
      },
      { replace: true },
    )

  const filtered = FILTERS.some((name) => params.has(name))
  const pages = result ? Math.max(1, Math.ceil(result.total / PAGE_SIZE)) : 1

  const filter = (name, label, options) => (
    <label>
      {label}
      <select value={params.get(name) ?? ''} onChange={(e) => change(name, e.target.value)}>
        <option value="">All</option>
        {options.map(([value, text]) => <option key={value} value={value}>{text}</option>)}
      </select>
    </label>
  )

  return (
    <section>
      <div className="page-head">
        <h1>Tasks</h1>
        <Link className="button" to="/tasks/new">New task</Link>
      </div>

      <div className="row">
        <label>
          Search
          <input type="search" maxLength={200} placeholder="Title or description"
            value={params.get('search') ?? ''} onChange={(e) => change('search', e.target.value)} />
        </label>
        {filter('status', 'Status', STATUSES.map((s) => [s, statusLabel(s)]))}
        {filter('priority', 'Priority', PRIORITIES.map((p) => [p, p]))}
        {filter('categoryId', 'Category', lookups.categories.map((c) => [c.id, c.name]))}
        {filter('assigneeId', 'Assignee', lookups.users.map((u) => [u.id, u.fullName]))}
      </div>

      <CsvActions
        filters={Object.fromEntries(FILTERS.map((name) => [name, params.get(name)]))}
        onImported={() => setImports((n) => n + 1)}
      />

      {error && <p className="error" role="alert">{error}</p>}
      {!result && !error && <p className="muted">Loading…</p>}
      {result?.total === 0 && (
        <p className="muted">{filtered ? 'No tasks match these filters.' : 'No tasks yet.'}</p>
      )}

      {result?.items.length > 0 && (
        <div className="table-wrap">
          <table>
            <thead>
              <tr><th>Title</th><th>Status</th><th>Priority</th><th>Due</th><th>Assignee</th></tr>
            </thead>
            <tbody>
              {result.items.map((task) => (
                <tr key={task.id}>
                  <td><Link to={`/tasks/${task.id}`}>{task.title}</Link></td>
                  <td>{statusLabel(task.status)}</td>
                  <td>{task.priority}</td>
                  <td className={isOverdue(task) ? 'error' : undefined}>
                    {formatDay(task.dueDate)}{isOverdue(task) && ' (overdue)'}
                  </td>
                  <td>{task.assigneeName ?? '—'}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {(pages > 1 || page > 1) && (
        <div className="actions pager">
          <button type="button" disabled={page <= 1} onClick={() => change('page', String(Math.min(page - 1, pages)))}>
            Previous
          </button>
          <span>Page {page} of {pages}</span>
          <button type="button" disabled={page >= pages} onClick={() => change('page', String(page + 1))}>
            Next
          </button>
        </div>
      )}
    </section>
  )
}
