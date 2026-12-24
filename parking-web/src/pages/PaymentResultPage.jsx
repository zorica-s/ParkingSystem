import { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { apiRequest } from '../api'

// SUCCESS_URL, FAILED_URL and ERROR_URL of the parking system.
// The PSP sends the user here after paying, with ?orderId=<MERCHANT_ORDER_ID>.
// This page only shows the result. The session is activated by the PSP's server-to-server call,
// not by opening this page.
export default function PaymentResultPage({ result }) {
  const [searchParams] = useSearchParams()
  const merchantOrderId = searchParams.get('orderId')
  const [order, setOrder] = useState(null)
  const [error, setError] = useState('')

  useEffect(() => {
    let tries = 0
    let timer

    async function load() {
      try {
        const loaded = await apiRequest('/orders/by-merchant-order/' + merchantOrderId)
        setOrder(loaded)
        // The status may arrive a moment later: ask again a few times while it is still PENDING.
        if (loaded.status === 'PENDING' && tries < 5) {
          tries++
          timer = setTimeout(load, 2000)
        }
      } catch (err) {
        setError(err.message)
      }
    }

    if (merchantOrderId) load()
    return () => clearTimeout(timer)
  }, [merchantOrderId])

  if (error) {
    return <div className="card"><p className="error">{error}</p></div>
  }
  if (!order) {
    return <div className="card"><p>Loading...</p></div>
  }

  const isExtension = order.type === 'EXTENSION'

  return (
    <div className="card">
      {order.status === 'PAID' && (
        <>
          <h1>Payment successful</h1>
          <p>
            Parking for <b>{order.plateNumber}</b> in <b>{order.zoneName}</b> is
            {isExtension ? ` extended by ${order.minutes} min` : ' active'}
            {order.parkingEndTime && <> until <b>{formatTime(order.parkingEndTime)}</b></>}.
          </p>
          <p className="muted">Paid {order.amount} {order.currency}</p>
          <Link className="button" to="/parking">My parking</Link>
        </>
      )}

      {order.status === 'FAILED' && (
        <>
          <h1>Payment failed</h1>
          {isExtension ? (
            <>
              <p>The payment was not successful, so the parking was not extended. Your paid time stays the same.</p>
              <Link className="button" to="/parking">My parking</Link>
            </>
          ) : (
            <>
              <p>The payment was not successful, so the parking was not started.</p>
              <Link className="button" to="/start">Try again</Link>
            </>
          )}
        </>
      )}

      {(order.status === 'REFUND_PENDING' || order.status === 'REFUNDED') && (
        <>
          <h1>{order.status === 'REFUNDED' ? 'Payment refunded' : 'Your money is being returned'}</h1>
          <p>
            The payment went through, but the parking for <b>{order.plateNumber}</b> could not be
            {isExtension ? ' extended' : ' started'}.
            {order.status === 'REFUNDED'
              ? ` ${order.amount} ${order.currency} was returned to your account.`
              : ` ${order.amount} ${order.currency} will be returned to your account in a few minutes.`}
          </p>
          <Link className="button" to="/parking">My parking</Link>
        </>
      )}

      {order.status === 'PENDING' && (
        <>
          <h1>{result === 'error' ? 'Something went wrong' : 'Payment is being confirmed'}</h1>
          <p>We don't have the final payment status yet. Please check My parking in a few minutes.</p>
          <Link className="button" to="/parking">My parking</Link>
        </>
      )}
    </div>
  )
}

function formatTime(iso) {
  return new Date(iso).toLocaleString([], { day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit' })
}
