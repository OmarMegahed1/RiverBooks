import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router-dom'
import { cartApi } from '../../lib/api/cartApi'

export function CartPage() {
  const { data, isLoading, error } = useQuery({
    queryKey: ['cart'],
    queryFn: async () => {
      const res = await cartApi.list()
      return res.cartItems
    },
  })

  const total =
    data?.reduce((sum, item) => sum + item.unitPrice * item.quantity, 0) ?? 0

  if (isLoading) return <p className="muted">Loading cart…</p>
  if (error) return <p className="error">{(error as Error).message}</p>

  return (
    <section>
      <h1>Your cart</h1>
      {!data?.length ? (
        <p>
          Your cart is empty. <Link to="/books">Browse books</Link>
        </p>
      ) : (
        <>
          <table className="data-table">
            <thead>
              <tr>
                <th>Book</th>
                <th>Qty</th>
                <th>Unit price</th>
                <th>Line total</th>
              </tr>
            </thead>
            <tbody>
              {data.map((item) => (
                <tr key={item.id}>
                  <td>{item.description}</td>
                  <td>{item.quantity}</td>
                  <td>${item.unitPrice.toFixed(2)}</td>
                  <td>${(item.unitPrice * item.quantity).toFixed(2)}</td>
                </tr>
              ))}
            </tbody>
          </table>
          <p className="cart-total">
            <strong>Total: ${total.toFixed(2)}</strong>
          </p>
          <Link
            to="/checkout"
            className={`btn btn-primary ${!data.length ? 'disabled' : ''}`}
          >
            Proceed to checkout
          </Link>
        </>
      )}
    </section>
  )
}
