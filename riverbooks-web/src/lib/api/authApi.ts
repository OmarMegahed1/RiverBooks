import { apiRequest } from './client'
import type { LoginResponse } from './types'

export const authApi = {
  register: (email: string, password: string) =>
    apiRequest<void>('/users', {
      method: 'POST',
      body: JSON.stringify({ email, password }),
    }),

  login: async (email: string, password: string): Promise<LoginResponse> => {
    const res = await fetch(
      `${import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5125'}/users/login`,
      {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          Accept: 'application/json',
        },
        body: JSON.stringify({ email, password }),
      },
    )

    if (!res.ok) {
      const text = await res.text()
      let message = res.statusText
      try {
        const body = JSON.parse(text)
        if (body.detail) message = body.detail
      } catch {
        if (text) message = text
      }
      throw { status: res.status, message }
    }

    const data = await res.json()

    if (typeof data === 'string') {
      return { accessToken: data, email, isStaff: false }
    }

    return data as LoginResponse
  },
}
