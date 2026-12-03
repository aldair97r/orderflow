import { create } from 'zustand'
import type { Role } from '../api/types'

export interface Session {
  accessToken: string
  userId: string
  role: Role
  storeId: string | null
  expiresAt: number
}

type AuthStatus = 'unknown' | 'authenticated' | 'anonymous'

interface AuthState {
  status: AuthStatus
  session: Session | null
  signIn: (accessToken: string) => void
  signOut: () => void
}

// Leer el JWT en el cliente es solo para la UI (rol, caducidad). La seguridad la decide el backend.
function decode(accessToken: string): Session {
  const payload = accessToken.split('.')[1].replace(/-/g, '+').replace(/_/g, '/')
  const claims = JSON.parse(atob(payload)) as {
    sub: string
    role: Role | Role[]
    store_id?: string
    exp: number
  }
  return {
    accessToken,
    userId: claims.sub,
    role: Array.isArray(claims.role) ? claims.role[0] : claims.role,
    storeId: claims.store_id ?? null,
    expiresAt: claims.exp * 1000,
  }
}

// El access token vive SOLO en memoria: ni localStorage ni sessionStorage, donde un XSS lo leería.
// Al recargar la página se pierde y se recupera con la cookie HttpOnly del refresh token.
export const useAuthStore = create<AuthState>()((set) => ({
  status: 'unknown',
  session: null,
  signIn: (accessToken) => set({ status: 'authenticated', session: decode(accessToken) }),
  signOut: () => set({ status: 'anonymous', session: null }),
}))