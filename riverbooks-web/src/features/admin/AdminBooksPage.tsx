import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { booksApi } from '../../lib/api/booksApi'
import type { ApiError, CreateBookRequest } from '../../lib/api/types'

export function AdminBooksPage() {
  const queryClient = useQueryClient()
  const [form, setForm] = useState<CreateBookRequest>({
    title: '',
    author: '',
    price: 0,
  })
  const [priceBookId, setPriceBookId] = useState('')
  const [newPrice, setNewPrice] = useState(0)
  const [message, setMessage] = useState<string | null>(null)

  const { data: books, isLoading } = useQuery({
    queryKey: ['books'],
    queryFn: async () => (await booksApi.list()).books,
  })

  const createBook = useMutation({
    mutationFn: () => booksApi.create(form),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['books'] })
      setMessage('Book created.')
      setForm({ title: '', author: '', price: 0 })
    },
    onError: (err: ApiError) => setMessage(err.message),
  })

  const updatePrice = useMutation({
    mutationFn: () => booksApi.updatePrice(priceBookId, newPrice),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['books'] })
      setMessage('Price updated.')
    },
    onError: (err: ApiError) => setMessage(err.message),
  })

  const deleteBook = useMutation({
    mutationFn: (id: string) => booksApi.delete(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['books'] })
      setMessage('Book deleted.')
    },
    onError: (err: ApiError) => setMessage(err.message),
  })

  return (
    <section>
      <h1>Books management</h1>
      {message && <p className="success">{message}</p>}

      <h2>Create book</h2>
      <form
        className="form-card"
        onSubmit={(e) => {
          e.preventDefault()
          createBook.mutate()
        }}
      >
        <label>
          Id (optional)
          <input
            value={form.id ?? ''}
            onChange={(e) =>
              setForm({ ...form, id: e.target.value || undefined })
            }
          />
        </label>
        <label>
          Title
          <input
            value={form.title}
            onChange={(e) => setForm({ ...form, title: e.target.value })}
            required
          />
        </label>
        <label>
          Author
          <input
            value={form.author}
            onChange={(e) => setForm({ ...form, author: e.target.value })}
            required
          />
        </label>
        <label>
          Price
          <input
            type="number"
            step="0.01"
            value={form.price}
            onChange={(e) => setForm({ ...form, price: Number(e.target.value) })}
            required
          />
        </label>
        <button type="submit" className="btn btn-primary">
          Create
        </button>
      </form>

      <h2>Update price</h2>
      <form
        className="form-card inline-form"
        onSubmit={(e) => {
          e.preventDefault()
          updatePrice.mutate()
        }}
      >
        <label>
          Book
          <select
            value={priceBookId}
            onChange={(e) => setPriceBookId(e.target.value)}
            required
          >
            <option value="">Select…</option>
            {books?.map((b) => (
              <option key={b.id} value={b.id}>
                {b.title}
              </option>
            ))}
          </select>
        </label>
        <label>
          New price
          <input
            type="number"
            step="0.01"
            value={newPrice}
            onChange={(e) => setNewPrice(Number(e.target.value))}
          />
        </label>
        <button type="submit" className="btn btn-primary">
          Update
        </button>
      </form>

      <h2>All books</h2>
      {isLoading ? (
        <p className="muted">Loading…</p>
      ) : (
        <table className="data-table">
          <thead>
            <tr>
              <th>Title</th>
              <th>Author</th>
              <th>Price</th>
              <th></th>
            </tr>
          </thead>
          <tbody>
            {books?.map((b) => (
              <tr key={b.id}>
                <td>{b.title}</td>
                <td>{b.author}</td>
                <td>${b.price.toFixed(2)}</td>
                <td>
                  <button
                    type="button"
                    className="btn btn-danger"
                    onClick={() => {
                      if (confirm(`Delete "${b.title}"?`)) deleteBook.mutate(b.id)
                    }}
                  >
                    Delete
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </section>
  )
}
