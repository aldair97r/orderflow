import { useAuthStore } from '../auth/session'
import type { ProblemDetails } from './types'

export class ApiError extends Error {
  readonly status: number
  readonly problem?: ProblemDetails

  constructor(status: number, problem?: ProblemDetails) {
    super(problem?.detail ?? problem?.title ?? `HTTP ${status}`)
    this.status = status
    this.problem = problem
  }
}

let refreshInFlight: Promise<string | null> | null = null

// Single-flight: si varias peticiones necesitan refrescar a la vez, solo sale UN refresh y todas
// esperan la misma promesa. Es obligatorio: el backend rota el refresh token y, si ve uno ya usado,
// lo trata como robado y revoca toda la familia (cerraría la sesión).
export function refreshAccessToken(): Promise<string | null> {
  refreshInFlight ??= doRefresh().finally(() => {
    refreshInFlight = null
  })
  return refreshInFlight
}

async function doRefresh(): Promise<string | null> {
  const { signIn, signOut } = useAuthStore.getState()
  try {
    // Sin cabeceras: la cookie HttpOnly "of_refresh" la añade el navegador.
    const res = await fetch('/api/v1/auth/refresh', { method: 'POST' })
    if (!res.ok) {
      signOut()
      return null
    }
    const { accessToken } = (await res.json()) as { accessToken: string }
    signIn(accessToken)
    return accessToken
  } catch {
    signOut()
    return null
  }
}

// Refresca de forma proactiva si quedan menos de 30 s, para no gastar una petición en recibir un 401.
export async function getAccessToken(): Promise<string | null> {
  const session = useAuthStore.getState().session
  if (!session) return null
  if (session.expiresAt - Date.now() > 30_000) return session.accessToken
  return refreshAccessToken()
}

export async function api<T = unknown>(path: string, init: RequestInit = {}, retryOn401 = true): Promise<T> {
  const headers = new Headers(init.headers)
  const token = await getAccessToken()
  if (token) headers.set('Authorization', `Bearer ${token}`)
  if (init.body) headers.set('Content-Type', 'application/json')

  const res = await fetch(path, { ...init, headers })

  // Plan B: el token pudo invalidarse antes de su caducidad. Un único reintento.
  if (res.status === 401 && retryOn401 && token && (await refreshAccessToken())) {
    return api<T>(path, init, false)
  }

  if (!res.ok) {
    const isJson = res.headers.get('Content-Type')?.includes('json')
    throw new ApiError(res.status, isJson ? ((await res.json()) as ProblemDetails) : undefined)
  }

  const text = await res.text()
  return (text ? JSON.parse(text) : undefined) as T
}