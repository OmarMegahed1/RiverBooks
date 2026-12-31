import { apiRequest } from './client'
import type { ListEmailsResponse, TopSalesResponse } from './types'

export const reportsApi = {
  topSales: (month: number, year: number) =>
    apiRequest<TopSalesResponse>(`/topsales?month=${month}&year=${year}`, { auth: true }),
  topSales2: (month: number, year: number) =>
    apiRequest<TopSalesResponse>(`/topsales2?month=${month}&year=${year}`, { auth: true }),
  emails: () => apiRequest<ListEmailsResponse>('/emails', { auth: true }),
  flushCache: () =>
    apiRequest<void>('/flushcache', { method: 'POST', auth: true, body: '{}' }),
}
