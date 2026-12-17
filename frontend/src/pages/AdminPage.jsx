import { useCallback, useEffect, useState } from 'react'
import { categoriesApi, lookupsApi, usersApi } from '../api/client'
import { useAuth } from '../auth/useAuth'

export default function AdminPage() {
  const { user: me } = useAuth()
  const [users, setUsers] = useState([])
  const [categories, setCategories] = useState([])
  const [name, setName] = useState('')
  const [editing, setEditing] = useState(null)
  const [error, setError] = useState(null)

  const load = useCallback(
    () =>
      Promise.all([usersApi.manage(), lookupsApi.categories()]).then(([people, list]) => {
        setUsers(people)
        setCategories(list)
      }),
    [],
  )

  useEffect(() => {
    load().catch((err) => setError(err.message))
  }, [load])

  // Makes a change, then reloads so the screen shows what the server has.
  const run = async (action) => {
    setError(null)
    try {
      await action()
      await load()
      return true
    } catch (err) {
      setError(err.message)
      return false
    }
  }

  const addCategory = async (event) => {
    event.preventDefault()
    if (await run(() => categoriesApi.create({ name }))) setName('')
  }

  const renameCategory = async (event) => {
    event.preventDefault()
    const { id, name: newName, description } = editing
    if (await run(() => categoriesApi.update(id, { name: newName, description }))) setEditing(null)
  }

  const removeCategory = (category) => {
    if (window.confirm(`Delete category "${category.name}"? Its tasks stay, without a category.`)) {
      void run(() => categoriesApi.remove(category.id))
    }
  }

  return (
    <section>
      <h1>Admin</h1>
      {error && <p className="error" role="alert">{error}</p>}

      <h2>Users</h2>
      <p className="muted">A new role applies the next time that person logs in.</p>
      <div className="table-wrap">
        <table>
          <thead>
            <tr><th>Name</th><th>Email</th><th>Role</th></tr>
          </thead>
          <tbody>
            {users.map((u) => (
              <tr key={u.id}>
                <td>{u.fullName}</td>
                <td>{u.email}</td>
                <td>
                  <select aria-label={`Role of ${u.fullName}`} value={u.role} disabled={u.id === me.id}
                    onChange={(e) => run(() => usersApi.changeRole(u.id, e.target.value))}>
                    <option value="User">User</option>
                    <option value="Admin">Admin</option>
                  </select>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <h2 className="section-gap">Categories</h2>
      <div className="table-wrap">
        <table>
          <tbody>
            {categories.map((category) => (
              <tr key={category.id}>
                {editing?.id === category.id ? (
                  <td colSpan={2}>
                    <form className="actions" onSubmit={renameCategory}>
                      <input aria-label="Category name" required maxLength={50} value={editing.name}
                        onChange={(e) => setEditing({ ...editing, name: e.target.value })} />
                      <button type="submit">Save</button>
                      <button type="button" onClick={() => setEditing(null)}>Cancel</button>
                    </form>
                  </td>
                ) : (
                  <>
                    <td>{category.name}</td>
                    <td>
                      <div className="actions">
                        <button type="button" onClick={() => setEditing(category)}>Rename</button>
                        <button type="button" className="danger" onClick={() => removeCategory(category)}>Delete</button>
                      </div>
                    </td>
                  </>
                )}
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <form className="inline-form" onSubmit={addCategory}>
        <label>
          New category
          <input required maxLength={50} value={name} onChange={(e) => setName(e.target.value)} />
        </label>
        <button type="submit">Add</button>
      </form>
    </section>
  )
}
