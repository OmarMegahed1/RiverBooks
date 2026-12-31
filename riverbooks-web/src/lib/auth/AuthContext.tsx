import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from 'react'
import { useNavigate } from 'react-router-dom'
import { jwtDecode } from 'jwt-decode'
import { authApi } from '../api/authApi'
import { setAuthToken, setOnUnauthorized } from '../api/client'
import type { LoginResponse } from '../api/types'

const STORAGE_KEY = 'riverbooks_token'

interface JwtPayload {
  EmailAddress?: string
  role?: string | string[]
  'http://schemas.microsoft.com/ws/2008/06/identity/claims/role'?: string | string[]
  exp?: number
}

interface AuthState {
  token: string | null
  email: string | null
  isStaff: boolean
  isAuthenticated: boolean
}

interface AuthContextValue extends AuthState {
  login: (email: string, password: string) => Promise<void>
  register: (email: string, password: string) => Promise<void>
  logout: () => void
}

const AuthContext = createContext<AuthContextValue | null>(null)

function parseStaffFromToken(token: string): boolean {
  try {
    const payload = jwtDecode<JwtPayload>(token)
    const roles =
      payload.role ??
      payload['http://schemas.microsoft.com/ws/2008/06/identity/claims/role']
    if (!roles) return false
    const list = Array.isArray(roles) ? roles : [roles]
    return list.includes('Staff')
  } catch {
    return false
  }
}

function loadStoredAuth(): AuthState {
  const token = sessionStorage.getItem(STORAGE_KEY)
  if (!token) {
    return { token: null, email: null, isStaff: false, isAuthenticated: false }
  }
  try {
    const payload = jwtDecode<JwtPayload>(token)
    return {
      token,
      email: payload.EmailAddress ?? null,
      isStaff: parseStaffFromToken(token),
      isAuthenticated: true,
    }
  } catch {
    sessionStorage.removeItem(STORAGE_KEY)
    return { token: null, email: null, isStaff: false, isAuthenticated: false }
  }
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const navigate = useNavigate()
  const [state, setState] = useState<AuthState>(loadStoredAuth)

  const logout = useCallback(() => {
    sessionStorage.removeItem(STORAGE_KEY)
    setAuthToken(null)
    setState({ token: null, email: null, isStaff: false, isAuthenticated: false })
  }, [])

  const applyLogin = useCallback((result: LoginResponse) => {
    const isStaff = result.isStaff ?? parseStaffFromToken(result.accessToken)
    sessionStorage.setItem(STORAGE_KEY, result.accessToken)
    setAuthToken(result.accessToken)
    setState({
      token: result.accessToken,
      email: result.email,
      isStaff,
      isAuthenticated: true,
    })
  }, [])

  useEffect(() => {
    setAuthToken(state.token)
    setOnUnauthorized(() => {
      logout()
      navigate('/login?expired=1')
    })
  }, [state.token, logout, navigate])

  const login = useCallback(
    async (email: string, password: string) => {
      const result = await authApi.login(email, password)
      applyLogin({
        accessToken: result.accessToken,
        email: result.email ?? email,
        isStaff: result.isStaff ?? parseStaffFromToken(result.accessToken),
      })
    },
    [applyLogin],
  )

  const register = useCallback(async (email: string, password: string) => {
    await authApi.register(email, password)
  }, [])

  const value = useMemo(
    () => ({
      ...state,
      login,
      register,
      logout,
    }),
    [state, login, register, logout],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth() {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth must be used within AuthProvider')
  return ctx
}
