import { Navigate, Route, Routes } from 'react-router'
import { useAuthStore } from './auth/session'
import { Layout } from './components/Layout'
import { RequireRole } from './components/RequireRole'
import { LoginPage } from './pages/LoginPage'
import { MyOrdersPage } from './pages/MyOrdersPage'
import { NewOrderPage } from './pages/NewOrderPage'
import { StoreBoardPage } from './pages/StoreBoardPage'

function HomeRedirect() {
  const role = useAuthStore((s) => s.session?.role)
  return <Navigate to={role === 'StoreManager' ? '/store' : '/orders'} replace />
}

export default function App() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route element={<Layout />}>
        <Route index element={<HomeRedirect />} />
        <Route element={<RequireRole role="Customer" />}>
          <Route path="orders" element={<MyOrdersPage />} />
          <Route path="orders/new" element={<NewOrderPage />} />
        </Route>
        <Route element={<RequireRole role="StoreManager" />}>
          <Route path="store" element={<StoreBoardPage />} />
        </Route>
      </Route>
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}