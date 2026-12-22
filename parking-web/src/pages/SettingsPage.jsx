import { useEffect, useState } from 'react'
import { apiRequest } from '../api'

// The user chooses how many minutes before the end of parking the e-mail is sent (default 5).
export default function SettingsPage() {
  const [minutes, setMinutes] = useState('')
  const [message, setMessage] = useState('')
  const [error, setError] = useState('')

  useEffect(() => {
    apiRequest('/users/me/settings')
      .then((s) => setMinutes(s.notifyMinutesBefore))
      .catch((err) => setError(err.message))
  }, [])

  async function handleSubmit(e) {
    e.preventDefault()
    setError('')
    setMessage('')
    try {
      const saved = await apiRequest('/users/me/settings', 'PUT', { notifyMinutesBefore: Number(minutes) })
      setMinutes(saved.notifyMinutesBefore)
      setMessage('Saved. Your active parkings use the new time too.')
    } catch (err) {
      setError(err.message)
    }
  }

  return (
    <div className="card">
      <h1>Settings</h1>
      <form onSubmit={handleSubmit}>
        <label>
          Send me an e-mail this many minutes before my parking ends
          <input type="number" min="1" max="60" value={minutes} onChange={(e) => setMinutes(e.target.value)} required />
        </label>
        {error && <p className="error">{error}</p>}
        {message && <p className="success">{message}</p>}
        <button type="submit">Save</button>
      </form>
    </div>
  )
}
