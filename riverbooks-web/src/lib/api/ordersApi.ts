import { apiRequest } from './client'
import type { ListOrdersResponse } from './types'

export const ordersApi = {
  list: () => apiRequest<ListOrdersResponse>('/orders', { auth: true }),
}
