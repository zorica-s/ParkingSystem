import { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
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
            {s.extensionCount > 0 && <p className="muted">Extended {s.extensionCount} time(s)</p>}
            {s.canExtend
              ? <ExtendForm session={s} />
              : <p className="muted">{s.extensionMessage}</p>}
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

// Extension is a new order (new payment) for the same session.
// The price shown here is only a preview: the backend calculates the real price.
function ExtendForm({ session }) {
  const navigate = useNavigate()
  const [minutes, setMinutes] = useState(session.minExtensionMinutes)
  const [error, setError] = useState('')
  const [sending, setSending] = useState(false)

  const options = []
  for (let m = session.minExtensionMinutes; m <= session.maxExtensionMinutes; m += 15) {
    options.push(m)
  }

  async function handleExtend() {
    setError('')
    setSending(true)
    try {
      const order = await apiRequest('/orders/extension', 'POST', { sessionId: session.id, minutes })
      navigate('/orders/' + order.id)
    } catch (err) {
      setError(err.message)
      setSending(false)
    }
  }

  const price = Math.round(session.pricePerHour * minutes / 60 * 100) / 100

  return (
    <div>
      <label>
        Extend by{' '}
        <select value={minutes} onChange={(e) => setMinutes(Number(e.target.value))}>
          {options.map((m) => <option key={m} value={m}>{m} min</option>)}
        </select>
      </label>{' '}
      <span className="muted">{price} {session.currency}</span>
      {error && <p className="error">{error}</p>}
      <button onClick={handleExtend} disabled={sending}>
        {sending ? 'Please wait...' : 'Extend'}
      </button>
    </div>
  )
}

function formatTime(iso) {
  return new Date(iso).toLocaleString([], { day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit' })
}

function minutesLeft(iso) {
  return Math.max(0, Math.round((new Date(iso) - new Date()) / 60000))
}
