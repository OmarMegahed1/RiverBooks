import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { Link } from 'react-router-dom'
import { addressesApi } from '../../lib/api/addressesApi'
import { cartApi } from '../../lib/api/cartApi'
import type { ApiError } from '../../lib/api/types'

export function CheckoutPage() {
  const queryClient = useQueryClient()
  const [shippingId, setShippingId] = useState('')
  const [billingId, setBillingId] = useState('')
  const [sameAsShipping, setSameAsShipping] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [orderId, setOrderId] = useState<string | null>(null)

  const { data: cart } = useQuery({
    queryKey: ['cart'],
    queryFn: async () => (await cartApi.list()).cartItems,
  })

  const { data: addresses } = useQuery({
    queryKey: ['addresses'],
    queryFn: async () => (await addressesApi.list()).addresses,
  })

  const checkout = useMutation({
    mutationFn: () =>
      cartApi.checkout(
        shippingId,
        sameAsShipping ? shippingId : billingId,
      ),
    onSuccess: (res) => {
      setOrderId(res.newOrderId)
      queryClient.invalidateQueries({ queryKey: ['cart'] })
      queryClient.invalidateQueries({ queryKey: ['orders'] })
    },
    onError: (err: ApiError) => setError(err.message),
  })

  const cartEmpty = !cart?.length

  if (orderId) {
    return (
      <section>
        <h1>Order placed</h1>
        <p className="success">Your order ID: {orderId}</p>
        <Link to="/orders" className="btn btn-primary">
          View orders
        </Link>
      </section>
    )
  }

  return (
    <section>
      <h1>Checkout</h1>
      {cartEmpty ? (
        <p>
          Your cart is empty. <Link to="/books">Browse books</Link>
        </p>
      ) : (
        <>
          <p>{cart?.length} line item(s) in cart.</p>
          {!addresses?.length ? (
            <p>
              Add a shipping address first.{' '}
              <Link to="/account/addresses">Manage addresses</Link>
            </p>
          ) : (
            <form
              className="form-card"
              onSubmit={(e) => {
                e.preventDefault()
                if (!shippingId) {
                  setError('Select a shipping address.')
                  return
                }
                checkout.mutate()
              }}
            >
              <label>
                Shipping address
                <select
                  value={shippingId}
                  onChange={(e) => setShippingId(e.target.value)}
                  required
                >
                  <option value="">Select…</option>
                  {addresses.map((a) => (
                    <option key={a.id} value={a.id}>
                      {a.street1}, {a.city}
                    </option>
                  ))}
                </select>
              </label>
              <label className="checkbox-row">
                <input
                  type="checkbox"
                  checked={sameAsShipping}
                  onChange={(e) => setSameAsShipping(e.target.checked)}
                />
                Billing same as shipping
              </label>
              {!sameAsShipping && (
                <label>
                  Billing address
                  <select
                    value={billingId}
                    onChange={(e) => setBillingId(e.target.value)}
                    required
                  >
                    <option value="">Select…</option>
                    {addresses.map((a) => (
                      <option key={a.id} value={a.id}>
                        {a.street1}, {a.city}
                      </option>
                    ))}
                  </select>
                </label>
              )}
              {error && <p className="error">{error}</p>}
              <button
                type="submit"
                className="btn btn-primary"
                disabled={checkout.isPending || cartEmpty}
              >
                {checkout.isPending ? 'Placing order…' : 'Place order'}
              </button>
            </form>
          )}
        </>
      )}
    </section>
  )
}
