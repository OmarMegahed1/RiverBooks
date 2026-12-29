import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { addressesApi, type AddAddressRequest } from '../../lib/api/addressesApi'
import type { ApiError } from '../../lib/api/types'

const emptyForm: AddAddressRequest = {
  street1: '',
  street2: '',
  city: '',
  state: '',
  postalCode: '',
  country: 'USA',
}

export function AddressesPage() {
  const queryClient = useQueryClient()
  const [form, setForm] = useState(emptyForm)
  const [error, setError] = useState<string | null>(null)

  const { data, isLoading } = useQuery({
    queryKey: ['addresses'],
    queryFn: async () => {
      const res = await addressesApi.list()
      return res.addresses
    },
  })

  const addAddress = useMutation({
    mutationFn: () => addressesApi.add(form),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['addresses'] })
      setForm(emptyForm)
      setError(null)
    },
    onError: (err: ApiError) => setError(err.message),
  })

  return (
    <section>
      <h1>Your addresses</h1>
      {isLoading ? (
        <p className="muted">Loading…</p>
      ) : (
        <ul className="address-list">
          {data?.map((a) => (
            <li key={a.id} className="card">
              <strong>{a.street1}</strong>
              {a.street2 && <span>, {a.street2}</span>}
              <br />
              {a.city}, {a.state} {a.postalCode}, {a.country}
              <br />
              <span className="muted">ID: {a.id}</span>
            </li>
          ))}
        </ul>
      )}

      <h2>Add address</h2>
      <form
        className="form-card"
        onSubmit={(e) => {
          e.preventDefault()
          addAddress.mutate()
        }}
      >
        {(['street1', 'street2', 'city', 'state', 'postalCode', 'country'] as const).map(
          (field) => (
            <label key={field}>
              {field}
              <input
                value={form[field]}
                onChange={(e) => setForm({ ...form, [field]: e.target.value })}
                required={field !== 'street2'}
              />
            </label>
          ),
        )}
        {error && <p className="error">{error}</p>}
        <button type="submit" className="btn btn-primary" disabled={addAddress.isPending}>
          Add address
        </button>
      </form>
    </section>
  )
}
