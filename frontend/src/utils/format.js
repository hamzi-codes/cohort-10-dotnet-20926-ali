export const STATUSES = ['Pending', 'InProgress', 'Completed']
export const PRIORITIES = ['Low', 'Medium', 'High']

export const statusLabel = (status) => (status === 'InProgress' ? 'In progress' : status)

// Due dates are calendar days ("2027-01-11"), so they are read as local, not UTC.
const toLocalDate = (day) => {
  const [year, month, date] = day.split('-').map(Number)
  return new Date(year, month - 1, date)
}

export const formatDay = (day) => (day ? toLocalDate(day).toLocaleDateString() : '—')

export const isOverdue = (task, now = new Date()) =>
  Boolean(task.dueDate) &&
  task.status !== 'Completed' &&
  toLocalDate(task.dueDate) < new Date(now.getFullYear(), now.getMonth(), now.getDate())
