import { useQuery } from '@tanstack/react-query'
import { ordersApi } from '../../lib/api/ordersApi'

export function OrdersPage() {
  const { data, isLoading, error } = useQuery({
    queryKey: ['orders'],
    queryFn: async () => {
      const res = await ordersApi.list()
      return res.orders
    },
  })

  if (isLoading) return <p className="muted">Loading orders…</p>
  if (error) return <p className="error">{(error as Error).message}</p>

  return (
    <section>
      <h1>Your orders</h1>
      {!data?.length ? (
        <p>No orders yet.</p>
      ) : (
        <table className="data-table">
          <thead>
            <tr>
              <th>Order ID</th>
              <th>Date</th>
              <th>Total</th>
            </tr>
          </thead>
          <tbody>
            {data.map((o) => (
              <tr key={o.orderId}>
                <td>{o.orderId}</td>
                <td>{new Date(o.dateCreated).toLocaleString()}</td>
                <td>${o.total.toFixed(2)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </section>
  )
}
