import { HubConnectionState } from '@microsoft/signalr'
import { useQueryClient } from '@tanstack/react-query'
import { Navigate, NavLink, Outlet } from 'react-router'
import { logout } from '../auth/authApi'
import { useAuthStore } from '../auth/session'
import { useOrderNotifications } from '../realtime/useOrderNotifications'

export function Layout() {
  const status = useAuthStore((s) => s.status)
  const session = useAuthStore((s) => s.session)
  const queryClient = useQueryClient()
  const live = useOrderNotifications()

  if (status === 'unknown') return <p className="center">Cargando…</p>
  if (!session) return <Navigate to="/login" replace />

  const handleLogout = async () => {
    await logout()
    queryClient.clear() // Que el siguiente usuario no vea datos cacheados del anterior.
  }

  return (
    <>
      <header className="topbar">
        <strong>OrderFlow</strong>
        <nav>
          {session.role === 'Customer' ? (
            <>
              <NavLink to="/orders" end>Mis pedidos</NavLink>
              <NavLink to="/orders/new">Nuevo pedido</NavLink>
            </>
          ) : (
            <NavLink to="/store">Cocina</NavLink>
          )}
        </nav>
        <span className={`live live-${live.toLowerCase()}`}>
          {live === HubConnectionState.Connected ? '● En directo' : `○ ${live}`}
        </span>
        <button onClick={() => void handleLogout()}>Salir</button>
      </header>
      <main>
        <Outlet />
      </main>
    </>
  )
}