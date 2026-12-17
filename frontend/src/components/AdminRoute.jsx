import { Navigate, Outlet } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'

/** Keeps non-admins off admin screens. The API enforces the same rule. */
export default function AdminRoute() {
  const { isAdmin } = useAuth()
  return isAdmin ? <Outlet /> : <Navigate to="/dashboard" replace />
}
