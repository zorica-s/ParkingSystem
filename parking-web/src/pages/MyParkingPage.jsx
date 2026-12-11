import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { apiRequest } from '../api'

export default function MyParkingPage() {
  const [sessions, setSessions] = useState(null)
  const [error, setError] = useState('')

  useEffect(() => {
    apiRequest('/sessions')
      .then(setSessions)
      .catch((err) => setError(err.message))
  }, [])

  if (error) {
    return <div className="card"><p className="error">{error}</p></div>
  }
  if (!sessions) {
    return <div className="card"><p>Loading...</p></div>
  }

  return (
    <div className="card">
      <h1>My parking</h1>

      <h2>Active</h2>
      {sessions.active.length === 0 ? (
        <p className="muted">No active parking. <Link to="/start">Start parking</Link></p>
      ) : (
        sessions.active.map((s) => (
          <div key={s.id} className="zone">
            <h2>{s.plateNumber} – {s.zoneName}</h2>
            <p>Until <b>{formatTime(s.endTime)}</b> ({minutesLeft(s.endTime)} min left)</p>
          </div>
        ))
      )}

      <h2>History</h2>
      {sessions.history.length === 0 ? (
        <p className="muted">No earlier parkings.</p>
      ) : (
        sessions.history.map((s) => (
          <div key={s.id} className="zone">
            <p><b>{s.plateNumber}</b> – {s.zoneName}</p>
            <p className="muted">{formatTime(s.startTime)} – {formatTime(s.endTime)}</p>
          </div>
        ))
      )}
    </div>
  )
}

function formatTime(iso) {
  return new Date(iso).toLocaleString([], { day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit' })
}

function minutesLeft(iso) {
  return Math.max(0, Math.round((new Date(iso) - new Date()) / 60000))
}
