import { clearSession, getSession } from '../auth/session'

const BASE_URL = import.meta.env.VITE_API_BASE_URL ?? ''

function errorMessage(data, status) {
  const fieldErrors = Object.values(data?.errors ?? {}).flat()
  if (fieldErrors.length > 0) return fieldErrors.join(' ')
  return data?.detail ?? data?.title ?? `Request failed (${status})`
}

/** Small fetch wrapper that adds the JWT and turns ProblemDetails errors into exceptions. */
export async function apiFetch(path, { method = 'GET', body, headers = {}, auth = true } = {}) {
  const token = auth ? getSession()?.token : null
  const response = await fetch(`${BASE_URL}${path}`, {
    method,
    headers: {
      'Content-Type': 'application/json',
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
      ...headers,
    },
    body: body === undefined ? undefined : JSON.stringify(body),
  })

  const isJson = response.headers.get('content-type')?.includes('json')
  const data = isJson ? await response.json() : null

  if (!response.ok) {
    // The server rejected this token, unless a newer one replaced it meanwhile.
    if (response.status === 401 && token && getSession()?.token === token) clearSession()
    const error = new Error(errorMessage(data, response.status))
    error.status = response.status
    throw error
  }
  return data
}

export const authApi = {
  login: (email, password) => apiFetch('/api/auth/login', { method: 'POST', body: { email, password }, auth: false }),
  register: (fullName, email, password) =>
    apiFetch('/api/auth/register', { method: 'POST', body: { fullName, email, password }, auth: false }),
}

export const tasksApi = {
  list: (query = {}) => {
    const params = new URLSearchParams(Object.entries(query).filter(([, value]) => value !== '' && value != null))
    return apiFetch(params.size > 0 ? `/api/tasks?${params}` : '/api/tasks')
  },
  summary: () => apiFetch('/api/tasks/summary'),
  get: (id) => apiFetch(`/api/tasks/${encodeURIComponent(id)}`),
  create: (task) => apiFetch('/api/tasks', { method: 'POST', body: task }),
  update: (id, task) => apiFetch(`/api/tasks/${encodeURIComponent(id)}`, { method: 'PUT', body: task }),
  changeStatus: (id, status) =>
    apiFetch(`/api/tasks/${encodeURIComponent(id)}/status`, { method: 'PATCH', body: { status } }),
  remove: (id) => apiFetch(`/api/tasks/${encodeURIComponent(id)}`, { method: 'DELETE' }),
}

export const lookupsApi = {
  users: () => apiFetch('/api/users'),
  categories: () => apiFetch('/api/categories'),
}

export const usersApi = {
  me: () => apiFetch('/api/users/me'),
  manage: () => apiFetch('/api/users/manage'),
  changeRole: (id, role) => apiFetch(`/api/users/${id}/role`, { method: 'PUT', body: { role } }),
}

export const categoriesApi = {
  create: (category) => apiFetch('/api/categories', { method: 'POST', body: category }),
  update: (id, category) => apiFetch(`/api/categories/${id}`, { method: 'PUT', body: category }),
  remove: (id) => apiFetch(`/api/categories/${id}`, { method: 'DELETE' }),
}
