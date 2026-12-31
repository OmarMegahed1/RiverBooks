/**
 * API types aligned with RiverBooks.Web OpenAPI (Swagger: /swagger/v1/swagger.json).
 * Regenerate when endpoints change:
 *   npx openapi-typescript http://localhost:5125/swagger/v1/swagger.json -o src/lib/api/generated.ts
 */
export type {
  BookDto,
  ListBooksResponse,
  CartItemDto,
  CartResponse,
  UserAddressDto,
  AddressListResponse,
  CheckoutResponse,
  OrderSummary,
  ListOrdersResponse,
  BookSalesResult,
  TopBooksByMonthReport,
  TopSalesResponse,
  EmailOutboxEntity,
  ListEmailsResponse,
  LoginResponse,
  CreateBookRequest,
  ApiError,
} from './types'
