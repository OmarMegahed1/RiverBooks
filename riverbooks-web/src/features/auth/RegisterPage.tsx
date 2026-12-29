import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { useAuth } from '../../lib/auth/AuthContext'
import type { ApiError } from '../../lib/api/types'

export function RegisterPage() {
  const { register, isAuthenticated } = useAuth()
  const navigate = useNavigate()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [loading, setLoading] = useState(false)

  if (isAuthenticated) {
    navigate('/books', { replace: true })
    return null
  }

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    setError(null)
    setLoading(true)
    try {
      await register(email, password)
      navigate('/login', { replace: true, state: { registered: true } })
    } catch (err) {
      const apiErr = err as ApiError
      const message = apiErr.message ?? 'Registration failed'
      const isDuplicateEmail =
        /already|taken|duplicate/i.test(message)
      setError(
        apiErr.status === 422 && isDuplicateEmail
          ? 'This email is already registered. Try logging in.'
          : message,
      )
    } finally {
      setLoading(false)
    }
  }

  return (
    <section className="auth-page">
      <h1>Create account</h1>
      <form onSubmit={handleSubmit} className="form-card">
        <label>
          Email
          <input
            type="email"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            required
          />
        </label>
        <label>
          Password
          <input
            type="password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            required
          />
        </label>
        {error && <p className="error">{error}</p>}
        <button type="submit" className="btn btn-primary" disabled={loading}>
          {loading ? 'Creating…' : 'Register'}
        </button>
      </form>
      <p>
        Already have an account? <Link to="/login">Log in</Link>
      </p>
    </section>
  )
}
