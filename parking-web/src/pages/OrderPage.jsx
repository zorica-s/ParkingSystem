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
    }
  }

  if (!order) {
    return <div className="card">{error ? <p className="error">{error}</p> : <p>Loading...</p>}</div>
  }

  const canPay = order.status === 'CREATED' || order.status === 'PENDING'

  return (
    <div className="card">
      <h1>Parking order</h1>
      <p>Zone: <b>{order.zoneName}</b></p>
      <p>Vehicle: <b>{order.plateNumber}</b></p>
      <p>Duration: <b>{order.minutes} min</b></p>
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
