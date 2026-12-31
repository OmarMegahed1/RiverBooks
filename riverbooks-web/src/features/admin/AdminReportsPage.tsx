import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { reportsApi } from '../../lib/api/reportsApi'

interface Props {
  variant: 'live' | 'ingested'
}

export function AdminReportsPage({ variant }: Props) {
  const now = new Date()
  const [month, setMonth] = useState(now.getMonth() + 1)
  const [year, setYear] = useState(now.getFullYear())

  const { data, isLoading, error } = useQuery({
    queryKey: ['topsales', variant, month, year],
    queryFn: () =>
      variant === 'live'
        ? reportsApi.topSales(month, year)
        : reportsApi.topSales2(month, year),
  })

  const report = data?.report

  return (
    <section>
      <h1>Top sales ({variant === 'live' ? 'live SQL' : 'event ingestion'})</h1>
      <div className="filter-row">
        <label>
          Month
          <input
            type="number"
            min={1}
            max={12}
            value={month}
            onChange={(e) => setMonth(Number(e.target.value))}
          />
        </label>
        <label>
          Year
          <input
            type="number"
            value={year}
            onChange={(e) => setYear(Number(e.target.value))}
          />
        </label>
      </div>
      {isLoading && <p className="muted">Loading…</p>}
      {error && <p className="error">{(error as Error).message}</p>}
      {report && (
        <>
          <p className="muted">
            {report.monthName} {report.year}
          </p>
          <table className="data-table">
            <thead>
              <tr>
                <th>Title</th>
                <th>Author</th>
                <th>Units</th>
                <th>Sales</th>
              </tr>
            </thead>
            <tbody>
              {report.results.map((r) => (
                <tr key={r.bookId}>
                  <td>{r.title}</td>
                  <td>{r.author}</td>
                  <td>{r.units}</td>
                  <td>${r.sales.toFixed(2)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </>
      )}
    </section>
  )
}
