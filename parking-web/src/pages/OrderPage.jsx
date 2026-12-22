import { useEffect, useState } from 'react'
import { useParams } from 'react-router-dom'
import { apiRequest } from '../api'

export default function OrderPage() {
  const { id } = useParams()
  const [order, setOrder] = useState(null)
  const [error, setError] = useState('')
  const [paying, setPaying] = useState(false)

  useEffect(() => {
    apiRequest('/orders/' + id)
      .then(setOrder)
      .catch((err) => setError(err.message))
  }, [id])

  async function handlePay() {
    setError('')
    // The button is disabled after the first click (double click protection).
    setPaying(true)
    try {
      const result = await apiRequest('/orders/' + id + '/pay', 'POST')
      // Go to the PSP checkout page, where the user chooses the payment method.
      window.location.href = result.checkoutUrl
    } catch (err) {
      setError(err.message)
      setPaying(false)
      // The status may have changed (e.g. the order was cancelled), so the order is loaded again.
      apiRequest('/orders/' + id).then(setOrder).catch(() => {})
    }
  }

  if (!order) {
    return <div className="card">{error ? <p className="error">{error}</p> : <p>Loading...</p>}</div>
  }

  const canPay = order.status === 'CREATED' || order.status === 'PENDING'

  return (
    <div className="card">
      <h1>{order.type === 'EXTENSION' ? 'Parking extension' : 'Parking order'}</h1>
      <p>Zone: <b>{order.zoneName}</b></p>
      <p>Vehicle: <b>{order.plateNumber}</b></p>
      <p>{order.type === 'EXTENSION' ? 'Extra time' : 'Duration'}: <b>{order.minutes} min</b></p>
      {order.type === 'EXTENSION' && order.parkingEndTime && (
        <p className="muted">Parking currently ends at {formatTime(order.parkingEndTime)}</p>
      )}
      <p className="price">{order.amount} {order.currency}</p>
      <p className="muted">Status: {order.status}</p>

      {error && <p className="error">{error}</p>}
      {canPay && (
        <button onClick={handlePay} disabled={paying}>
          {paying ? 'Going to payment...' : 'Pay'}
        </button>
      )}
    </div>
  )
}

function formatTime(iso) {
  return new Date(iso).toLocaleString([], { day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit' })
}
