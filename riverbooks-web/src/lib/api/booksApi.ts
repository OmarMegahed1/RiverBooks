import { apiRequest } from './client'
import type { BookDto, CreateBookRequest, ListBooksResponse } from './types'

export const booksApi = {
  list: () => apiRequest<ListBooksResponse>('/books'),
  getById: (id: string) => apiRequest<BookDto>(`/books/${id}`),
  create: (book: CreateBookRequest) =>
    apiRequest<void>('/books', {
      method: 'POST',
      auth: true,
      body: JSON.stringify(book),
    }),
  updatePrice: (id: string, newPrice: number) =>
    apiRequest<void>(`/books/${id}/pricehistory`, {
      method: 'POST',
      auth: true,
      body: JSON.stringify({ newPrice }),
    }),
  delete: (id: string) =>
    apiRequest<void>(`/books/${id}`, { method: 'DELETE', auth: true }),
}
