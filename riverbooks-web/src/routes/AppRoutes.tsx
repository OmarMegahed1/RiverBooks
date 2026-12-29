import { Navigate, Route, Routes } from 'react-router-dom'
import { AdminLayout, MainLayout } from '../components/Layout'
import { LoginPage } from '../features/auth/LoginPage'
import { RegisterPage } from '../features/auth/RegisterPage'
import { BookDetailPage } from '../features/books/BookDetailPage'
import { BookListPage } from '../features/books/BookListPage'
import { CartPage } from '../features/cart/CartPage'
import { CheckoutPage } from '../features/checkout/CheckoutPage'
import { OrdersPage } from '../features/orders/OrdersPage'
import { AddressesPage } from '../features/addresses/AddressesPage'
import { AdminBooksPage } from '../features/admin/AdminBooksPage'
import { AdminReportsPage } from '../features/admin/AdminReportsPage'
import { AdminEmailsPage } from '../features/admin/AdminEmailsPage'
import { AdminDevPage } from '../features/admin/AdminDevPage'
import { RequireAuth } from '../lib/auth/RequireAuth'
import { RequireStaff } from '../lib/auth/RequireStaff'

export function AppRoutes() {
  return (
    <Routes>
      <Route element={<MainLayout />}>
        <Route index element={<Navigate to="/books" replace />} />
        <Route path="books" element={<BookListPage />} />
        <Route path="books/:id" element={<BookDetailPage />} />
        <Route path="login" element={<LoginPage />} />
        <Route path="register" element={<RegisterPage />} />
        <Route
          path="cart"
          element={
            <RequireAuth>
              <CartPage />
            </RequireAuth>
          }
        />
        <Route
          path="checkout"
          element={
            <RequireAuth>
              <CheckoutPage />
            </RequireAuth>
          }
        />
        <Route
          path="orders"
          element={
            <RequireAuth>
              <OrdersPage />
            </RequireAuth>
          }
        />
        <Route
          path="account/addresses"
          element={
            <RequireAuth>
              <AddressesPage />
            </RequireAuth>
          }
        />
      </Route>

      <Route
        path="admin"
        element={
          <RequireStaff>
            <AdminLayout />
          </RequireStaff>
        }
      >
        <Route index element={<Navigate to="books" replace />} />
        <Route path="books" element={<AdminBooksPage />} />
        <Route path="reports" element={<AdminReportsPage variant="live" />} />
        <Route
          path="reports-ingested"
          element={<AdminReportsPage variant="ingested" />}
        />
        <Route path="emails" element={<AdminEmailsPage />} />
        {import.meta.env.DEV && <Route path="dev" element={<AdminDevPage />} />}
      </Route>
    </Routes>
  )
}
