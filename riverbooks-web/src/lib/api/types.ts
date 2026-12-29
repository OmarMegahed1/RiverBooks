export interface BookDto {
  id: string
  title: string
  author: string
  price: number
}

export interface ListBooksResponse {
  books: BookDto[]
}

export interface CartItemDto {
  id: string
  bookId: string
  description: string
  quantity: number
  unitPrice: number
}

export interface CartResponse {
  cartItems: CartItemDto[]
}

export interface UserAddressDto {
  id: string
  street1: string
  street2: string
  city: string
  state: string
  postalCode: string
  country: string
}

export interface AddressListResponse {
  addresses: UserAddressDto[]
}

export interface CheckoutResponse {
  newOrderId: string
}

export interface OrderSummary {
  orderId: string
  userId: string
  dateCreated: string
  dateShipped: string | null
  total: number
}

export interface ListOrdersResponse {
  orders: OrderSummary[]
}

export interface BookSalesResult {
  bookId: string
  title: string
  author: string
  units: number
  sales: number
}

export interface TopBooksByMonthReport {
  year: number
  month: number
  monthName: string
  results: BookSalesResult[]
}

export interface TopSalesResponse {
  report: TopBooksByMonthReport
}

export interface EmailOutboxEntity {
  id: string
  to: string
  from: string
  subject: string
  body: string
  dateTimeUtcProcessed: string | null
}

export interface ListEmailsResponse {
  count: number
  emails: EmailOutboxEntity[]
}

export interface LoginResponse {
  accessToken: string
  email: string
  isStaff: boolean
}

export interface ApiError {
  status: number
  message: string
  validationErrors?: Record<string, string[]>
}

export interface CreateBookRequest {
  id?: string
  title: string
  author: string
  price: number
}
