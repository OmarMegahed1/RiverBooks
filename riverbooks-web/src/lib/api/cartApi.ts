import { apiRequest } from './client'
import type { CartResponse, CheckoutResponse } from './types'

export const cartApi = {
  list: () => apiRequest<CartResponse>('/cart', { auth: true }),
  addItem: (bookId: string, quantity: number) =>
    apiRequest<void>('/cart', {
      method: 'POST',
      auth: true,
      body: JSON.stringify({ bookId, quantity }),
    }),
  checkout: (shippingAddressId: string, billingAddressId: string) =>
    apiRequest<CheckoutResponse>('/cart/checkout', {
      method: 'POST',
      auth: true,
      body: JSON.stringify({ shippingAddressId, billingAddressId }),
    }),
}
