import { Link, Outlet } from 'react-router-dom'
import { useAuth } from '../lib/auth/AuthContext'

export function MainLayout() {
  const { isAuthenticated, isStaff, email, logout } = useAuth()

  return (
    <div className="app-shell">
      <header className="app-header">
        <Link to="/" className="brand">
          RiverBooks
        </Link>
        <nav className="nav">
          <Link to="/books">Books</Link>
          {isAuthenticated && (
            <>
              <Link to="/cart">Cart</Link>
              <Link to="/checkout">Checkout</Link>
              <Link to="/orders">Orders</Link>
              <Link to="/account/addresses">Addresses</Link>
            </>
          )}
          {isStaff && <Link to="/admin">Admin</Link>}
        </nav>
        <div className="nav-auth">
          {isAuthenticated ? (
            <>
              <span className="user-email">{email}</span>
              <button type="button" className="btn btn-ghost" onClick={logout}>
                Log out
              </button>
            </>
          ) : (
            <>
              <Link to="/login">Log in</Link>
              <Link to="/register" className="btn btn-primary">
                Register
              </Link>
            </>
          )}
        </div>
      </header>
      <main className="app-main">
        <Outlet />
      </main>
    </div>
  )
}

export function AdminLayout() {
  const { logout } = useAuth()

  return (
    <div className="app-shell admin-shell">
      <aside className="admin-sidebar">
        <Link to="/" className="brand">
          RiverBooks
        </Link>
        <p className="admin-label">Admin</p>
        <nav>
          <Link to="/admin/books">Books</Link>
          <Link to="/admin/reports">Top sales (live)</Link>
          <Link to="/admin/reports-ingested">Top sales (ingested)</Link>
          <Link to="/admin/emails">Email outbox</Link>
          {import.meta.env.DEV && <Link to="/admin/dev">Developer</Link>}
        </nav>
        <button type="button" className="btn btn-ghost" onClick={logout}>
          Log out
        </button>
      </aside>
      <main className="app-main admin-main">
        <Outlet />
      </main>
    </div>
  )
}
