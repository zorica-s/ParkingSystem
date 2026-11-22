import { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { apiRequest } from '../api'

export default function StartParkingPage() {
  const navigate = useNavigate()
  const [zones, setZones] = useState([])
  const [vehicles, setVehicles] = useState([])
  const [zoneId, setZoneId] = useState('')
  const [vehicleId, setVehicleId] = useState('')
  const [minutes, setMinutes] = useState(60)
  const [error, setError] = useState('')

  useEffect(() => {
    async function load() {
      try {
        const loadedZones = await apiRequest('/zones')
        const loadedVehicles = await apiRequest('/vehicles')
        setZones(loadedZones)
        setVehicles(loadedVehicles)
        if (loadedZones.length > 0) setZoneId(loadedZones[0].id)
        if (loadedVehicles.length > 0) setVehicleId(loadedVehicles[0].id)
      } catch (err) {
        setError(err.message)
      }
    }
    load()
  }, [])

  const zone = zones.find((z) => z.id === zoneId)

  async function handleSubmit(e) {
    e.preventDefault()
    setError('')
    try {
      const order = await apiRequest('/orders', 'POST', { zoneId, vehicleId, minutes: Number(minutes) })
      navigate('/orders/' + order.id)
    } catch (err) {
      setError(err.message)
    }
  }

  if (zones.length > 0 && vehicles.length === 0) {
    return (
      <div className="card">
        <h1>Start parking</h1>
        <p>
          First add a vehicle in <Link to="/vehicles">My vehicles</Link>.
        </p>
      </div>
    )
  }

  return (
    <div className="card">
      <h1>Start parking</h1>
      <form onSubmit={handleSubmit}>
        <label>
          Zone
          <select value={zoneId} onChange={(e) => setZoneId(e.target.value)}>
            {zones.map((z) => (
              <option key={z.id} value={z.id}>{z.name}</option>
            ))}
          </select>
        </label>

        {zone && (
          <p className="muted">
            {zone.pricePerHour} {zone.currency}/h, {zone.minMinutes} - {zone.maxMinutes} min,
            charging {zone.chargeFrom} - {zone.chargeTo}
          </p>
        )}

        <label>
          Vehicle
          <select value={vehicleId} onChange={(e) => setVehicleId(e.target.value)}>
            {vehicles.map((v) => (
              <option key={v.id} value={v.id}>{v.plateNumber}</option>
            ))}
          </select>
        </label>

        <label>
          Duration (minutes)
          <input type="number" value={minutes} onChange={(e) => setMinutes(e.target.value)} required />
        </label>

        {error && <p className="error">{error}</p>}
        <button type="submit">Calculate price</button>
      </form>
    </div>
  )
}
