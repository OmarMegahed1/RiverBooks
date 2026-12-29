import { Navigate } from 'react-router-dom'
import { useAuth } from './AuthContext'
import { RequireAuth } from './RequireAuth'

export function RequireStaff({ children }: { children: React.ReactNode }) {
  const { isStaff } = useAuth()

  return (
    <RequireAuth>
      {isStaff ? children : <Navigate to="/" replace />}
    </RequireAuth>
  )
}
