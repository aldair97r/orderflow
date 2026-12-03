import { Navigate, Outlet } from 'react-router'
import type { Role } from '../api/types'
import { useAuthStore } from '../auth/session'

// Esto es UX, no seguridad: la autorización real la aplica el backend (403/404).
export function RequireRole({ role }: { role: Role }) {
  const sessionRole = useAuthStore((s) => s.session?.role)
  return sessionRole === role ? <Outlet /> : <Navigate to="/" replace />
}