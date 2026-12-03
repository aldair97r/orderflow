import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link } from 'react-router'
import { api } from '../api/client'
import type { OrderStatus, OrderSummary } from '../api/types'
import { formatMoney, formatTime, STATUS_LABEL } from '../lib/format'

const CANCELLABLE: OrderStatus[] = ['Pending', 'Confirmed']

export function MyOrdersPage() {
  const queryClient = useQueryClient()
  const orders = useQuery({
    queryKey: ['orders', 'mine'],
    queryFn: () => api<OrderSummary[]>('/api/v1/orders'),
  })

  const cancel = useMutation({
    mutationFn: (id: string) => api(`/api/v1/orders/${id}/cancel`, { method: 'POST' }),
    onSettled: () => queryClient.invalidateQueries({ queryKey: ['orders'] }),
  })

  if (orders.isPending) return <p>Cargando pedidos…</p>
  if (orders.isError) return <p className="error">{orders.error.message}</p>

  return (
    <section className="card">
      <div className="row">
        <h2>Mis pedidos</h2>
        <Link to="/orders/new">+ Nuevo pedido</Link>
      </div>
      {orders.data.length === 0 ? (
        <p>Aún no tienes pedidos.</p>
      ) : (
        <table>
          <thead>
            <tr><th>Fecha</th><th>Artículos</th><th>Total</th><th>Estado</th><th /></tr>
          </thead>
          <tbody>
            {orders.data.map((o) => (
              <tr key={o.id}>
                <td>{formatTime(o.createdAt)}</td>
                <td>{o.items}</td>
                <td>{formatMoney(o.total, o.currency)}</td>
                <td><span className={`badge badge-${o.status}`}>{STATUS_LABEL[o.status]}</span></td>
                <td>
                  {CANCELLABLE.includes(o.status) && (
                    <button
                      disabled={cancel.isPending && cancel.variables === o.id}
                      onClick={() => cancel.mutate(o.id)}
                    >
                      Cancelar
                    </button>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
      <span className="error">{cancel.error?.message}</span>
    </section>
  )
}