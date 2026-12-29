import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { reportsApi } from '../../lib/api/reportsApi'

export function AdminDevPage() {
  const [message, setMessage] = useState<string | null>(null)

  const flush = useMutation({
    mutationFn: () => reportsApi.flushCache(),
    onSuccess: () => setMessage('Redis cache flushed.'),
    onError: (err) => setMessage((err as Error).message),
  })

  return (
    <section>
      <h1>Developer tools</h1>
      <p className="muted">Development only. Clears the Redis address cache.</p>
      <button
        type="button"
        className="btn btn-danger"
        disabled={flush.isPending}
        onClick={() => {
          if (confirm('Flush Redis cache?')) flush.mutate()
        }}
      >
        Flush cache
      </button>
      {message && <p className="success">{message}</p>}
    </section>
  )
}
