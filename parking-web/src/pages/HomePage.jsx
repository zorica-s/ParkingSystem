import { useAuth } from '../AuthContext'

// Placeholder start page. Vehicles, zones and parking will be added here in the next steps.
export default function HomePage() {
  const { user } = useAuth()

  return (
    <div className="card">
      <h1>Welcome, {user.fullName}</h1>
      <p>You are logged in as {user.email}.</p>
    </div>
  )
}
