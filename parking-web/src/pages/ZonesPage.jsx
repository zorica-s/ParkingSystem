import { useEffect, useState } from 'react'
import { apiRequest } from '../api'

export default function ZonesPage() {
  const [zones, setZones] = useState([])
  const [error, setError] = useState('')

  useEffect(() => {
    apiRequest('/zones')
      .then(setZones)
      .catch((err) => setError(err.message))
  }, [])

  return (
    <div className="card">
      <h1>Parking zones</h1>
      {error && <p className="error">{error}</p>}

      {zones.map((zone) => (
        <div key={zone.id} className="zone">
          <h2>{zone.name}</h2>
          <p className="muted">{zone.address}</p>
          <p>
            <b>{zone.pricePerHour} {zone.currency}</b> per hour
          </p>
          <p>Duration: {zone.minMinutes} - {zone.maxMinutes} min</p>
          <p>Charging hours: {zone.chargeFrom} - {zone.chargeTo}</p>
          <p>
            Extension:{' '}
            {zone.extensionAllowed ? `allowed, up to ${zone.maxExtensions} times` : 'not allowed'}
          </p>
        </div>
      ))}
    </div>
  )
}
