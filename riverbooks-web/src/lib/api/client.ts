import type { ApiError } from './types'

const baseUrl = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5125'

let authToken: string | null = null
let onUnauthorized: (() => void) | null = null

export function setAuthToken(token: string | null) {
  authToken = token
}

export function getAuthToken() {
  return authToken
}

export function setOnUnauthorized(handler: () => void) {
  onUnauthorized = handler
}

async function parseError(res: Response): Promise<ApiError> {
  let message = res.statusText
  const validationErrors: Record<string, string[]> = {}
  const text = await res.text()

  if (text) {
    try {
      const body = JSON.parse(text) as Record<string, unknown>
      if (typeof body.detail === 'string') message = body.detail
      else if (typeof body.title === 'string') message = body.title
      if (body.errors && typeof body.errors === 'object') {
        for (const [key, val] of Object.entries(body.errors)) {
          validationErrors[key] = Array.isArray(val) ? (val as string[]) : [String(val)]
        }
      }
    } catch {
      message = text
    }
  }

  return { status: res.status, message, validationErrors }
}

export async function apiRequest<T>(
  path: string,
  options: RequestInit & { auth?: boolean } = {},
): Promise<T> {
  const { auth = false, headers: initHeaders, ...rest } = options
  const headers = new Headers(initHeaders)

  if (!headers.has('Content-Type') && rest.body) {
    headers.set('Content-Type', 'application/json')
  }
  headers.set('Accept', 'application/json')

  if (auth && authToken) {
    headers.set('Authorization', `Bearer ${authToken}`)
  }

  const res = await fetch(`${baseUrl}${path}`, {
    ...rest,
    headers,
    credentials: 'omit',
  })

  if (res.status === 401) {
    onUnauthorized?.()
    throw await parseError(res)
  }

  if (!res.ok) {
    throw await parseError(res)
  }

  if (res.status === 204) {
    return undefined as T
  }

  const text = await res.text()
  if (!text) return undefined as T

  return JSON.parse(text) as T
}

export { baseUrl }
