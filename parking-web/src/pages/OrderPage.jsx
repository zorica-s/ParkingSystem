import { useEffect, useState } from 'react'
import { useParams } from 'react-router-dom'
import { apiRequest } from '../api'

export default function OrderPage() {
  const { id } = useParams()
  const [order, setOrder] = useState(null)
  const [error, setError] = useState('')

  useEffect(() => {
    apiRequest('/orders/' + id)
      .then(setOrder)
      .catch((err) => setError(err.message))
  }, [id])

  if (error) {
    return <div className="card"><p className="error">{error}</p></div>
  }

  if (!order) {
    return <div className="card"><p>Loading...</p></div>
  }

  return (
    <div className="card">
      <h1>Parking order</h1>
      <p>Zone: <b>{order.zoneName}</b></p>
      <p>Vehicle: <b>{order.plateNumber}</b></p>
      <p>Duration: <b>{order.minutes} min</b></p>
      <p className="price">{order.amount} {order.currency}</p>
      <p className="muted">Status: {order.status}</p>

      {/* Payment is added in the card payment task. */}
      <button disabled>Pay</button>
    </div>
  )
}
