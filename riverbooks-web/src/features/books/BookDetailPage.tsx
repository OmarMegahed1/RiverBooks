import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { booksApi } from '../../lib/api/booksApi'
import { cartApi } from '../../lib/api/cartApi'
import { useAuth } from '../../lib/auth/AuthContext'
import type { ApiError } from '../../lib/api/types'

export function BookDetailPage() {
  const { id } = useParams<{ id: string }>()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const { isAuthenticated } = useAuth()
  const [quantity, setQuantity] = useState(1)
  const [message, setMessage] = useState<string | null>(null)

  const { data: book, isLoading, error } = useQuery({
    queryKey: ['books', id],
    queryFn: () => booksApi.getById(id!),
    enabled: !!id,
  })

  const addToCart = useMutation({
    mutationFn: () => cartApi.addItem(id!, quantity),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['cart'] })
      setMessage('Added to cart.')
    },
    onError: (err: ApiError) => setMessage(err.message),
  })

  if (isLoading) return <p className="muted">Loading…</p>
  if (error || !book) return <p className="error">Book not found.</p>

  return (
    <section className="book-detail">
      <Link to="/books" className="back-link">
        ← Back to catalog
      </Link>
      <h1>{book.title}</h1>
      <p className="muted">{book.author}</p>
      <p className="price">${book.price.toFixed(2)}</p>

      {isAuthenticated ? (
        <div className="add-cart-row">
          <label>
            Quantity
            <input
              type="number"
              min={1}
              value={quantity}
              onChange={(e) => setQuantity(Number(e.target.value))}
            />
          </label>
          <button
            type="button"
            className="btn btn-primary"
            disabled={addToCart.isPending}
            onClick={() => addToCart.mutate()}
          >
            Add to cart
          </button>
        </div>
      ) : (
        <p>
          <Link to="/login">Log in</Link> to add items to your cart.
        </p>
      )}

      {message && <p className={addToCart.isError ? 'error' : 'success'}>{message}</p>}
      {addToCart.isSuccess && (
        <button type="button" className="btn btn-ghost" onClick={() => navigate('/cart')}>
          Go to cart
        </button>
      )}
    </section>
  )
}
