import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router-dom'
import { booksApi } from '../../lib/api/booksApi'

export function BookListPage() {
  const { data, isLoading, error } = useQuery({
    queryKey: ['books'],
    queryFn: async () => {
      const res = await booksApi.list()
      return res.books
    },
  })

  if (isLoading) return <p className="muted">Loading books…</p>
  if (error) return <p className="error">{(error as Error).message}</p>

  return (
    <section>
      <h1>Book catalog</h1>
      <div className="book-grid">
        {data?.map((book) => (
          <article key={book.id} className="card book-card">
            <h2>{book.title}</h2>
            <p className="muted">{book.author}</p>
            <p className="price">${book.price.toFixed(2)}</p>
            <Link to={`/books/${book.id}`} className="btn btn-primary">
              View details
            </Link>
          </article>
        ))}
      </div>
    </section>
  )
}
