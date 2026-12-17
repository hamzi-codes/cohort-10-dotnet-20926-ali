import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { usersApi } from '../api/client'
import { useAuth } from '../auth/useAuth'

export default function ProfilePage() {
  const { logout } = useAuth()
  const navigate = useNavigate()
  const [profile, setProfile] = useState(null)
  const [error, setError] = useState(null)

  useEffect(() => {
    let cancelled = false
    usersApi
      .me()
      .then((data) => !cancelled && setProfile(data))
      .catch((err) => !cancelled && setError(err.message))
    return () => {
      cancelled = true
    }
  }, [])

  const handleLogout = () => {
    logout()
    void navigate('/login')
  }

  return (
    <section>
      <h1>Profile</h1>
      {error && <p className="error" role="alert">{error}</p>}
      {!profile && !error && <p className="muted">Loading…</p>}
      {profile && (
        <dl className="card profile">
          <dt>Name</dt>
          <dd>{profile.fullName}</dd>
          <dt>Email</dt>
          <dd>{profile.email}</dd>
          <dt>Role</dt>
          <dd>{profile.role}</dd>
          <dt>Member since</dt>
          <dd>{new Date(profile.createdAt).toLocaleDateString()}</dd>
        </dl>
      )}
      <p><button type="button" onClick={handleLogout}>Log out</button></p>
    </section>
  )
}
