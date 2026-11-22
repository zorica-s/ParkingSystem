import { useEffect, useState } from 'react'
import { apiRequest } from '../api'

export default function VehiclesPage() {
  const [vehicles, setVehicles] = useState([])
  const [plateNumber, setPlateNumber] = useState('')
  const [error, setError] = useState('')

  async function loadVehicles() {
    try {
      setVehicles(await apiRequest('/vehicles'))
    } catch (err) {
      setError(err.message)
    }
  }

  useEffect(() => {
    loadVehicles()
  }, [])

  async function handleAdd(e) {
    e.preventDefault()
    setError('')
    try {
      await apiRequest('/vehicles', 'POST', { plateNumber })
      setPlateNumber('')
      loadVehicles()
    } catch (err) {
      setError(err.message)
    }
  }

  async function handleDelete(id) {
    setError('')
    try {
      await apiRequest('/vehicles/' + id, 'DELETE')
      loadVehicles()
    } catch (err) {
      setError(err.message)
    }
  }

  return (
    <div className="card">
      <h1>My vehicles</h1>

      {vehicles.length === 0 ? (
        <p>You don't have any vehicles yet.</p>
      ) : (
        <ul className="list">
          {vehicles.map((v) => (
            <li key={v.id}>
              <span>{v.plateNumber}</span>
              <button className="small" onClick={() => handleDelete(v.id)}>Delete</button>
            </li>
          ))}
        </ul>
      )}

      <form onSubmit={handleAdd}>
        <label>
          Plate number
          <input value={plateNumber} onChange={(e) => setPlateNumber(e.target.value)} placeholder="NS-123-AB" required />
        </label>
        {error && <p className="error">{error}</p>}
        <button type="submit">Add vehicle</button>
      </form>
    </div>
  )
}
