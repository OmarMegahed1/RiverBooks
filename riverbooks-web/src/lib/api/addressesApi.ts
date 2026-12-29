import { apiRequest } from './client'
import type { AddressListResponse } from './types'

export interface AddAddressRequest {
  street1: string
  street2: string
  city: string
  state: string
  postalCode: string
  country: string
}

export const addressesApi = {
  list: () => apiRequest<AddressListResponse>('/users/addresses', { auth: true }),
  add: (address: AddAddressRequest) =>
    apiRequest<void>('/users/addresses', {
      method: 'POST',
      auth: true,
      body: JSON.stringify(address),
    }),
}
