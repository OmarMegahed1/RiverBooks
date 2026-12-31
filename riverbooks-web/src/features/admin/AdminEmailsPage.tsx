import { useQuery } from '@tanstack/react-query'
import { reportsApi } from '../../lib/api/reportsApi'

export function AdminEmailsPage() {
  const { data, isLoading, error } = useQuery({
    queryKey: ['emails'],
    queryFn: () => reportsApi.emails(),
  })

  if (isLoading) return <p className="muted">Loading…</p>
  if (error) return <p className="error">{(error as Error).message}</p>

  return (
    <section>
      <h1>Email outbox</h1>
      <p className="muted">{data?.count ?? 0} email(s)</p>
      <table className="data-table">
        <thead>
          <tr>
            <th>To</th>
            <th>Subject</th>
            <th>Processed</th>
          </tr>
        </thead>
        <tbody>
          {data?.emails.map((e) => (
            <tr key={e.id}>
              <td>{e.to}</td>
              <td>{e.subject}</td>
              <td>
                {e.dateTimeUtcProcessed
                  ? new Date(e.dateTimeUtcProcessed).toLocaleString()
                  : 'Pending'}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </section>
  )
}
