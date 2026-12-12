import { Link } from 'react-router-dom'
import { useAuth } from '../AuthContext'

export default function HomePage() {
  const { user } = useAuth()

  return (
    <div className="card">
      <h1>Welcome, {user.fullName}</h1>
      <p>You are logged in as {user.email}.</p>
      <Link className="button" to="/start">Start parking</Link>
      <Link className="button" to="/parking">My parking</Link>
    </div>
  )
}
