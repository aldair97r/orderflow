import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '../api/client'
import type { OrderStatus, OrderSummary } from '../api/types'
import { formatMoney, formatTime } from '../lib/format'

const COLUMNS: { status: OrderStatus; title: string; action?: { path: string; label: string } }[] = [
  { status: 'Pending', title: 'Esperando stock' },
  { status: 'Confirmed', title: 'Confirmados', action: { path: 'start-preparation', label: 'Empezar' } },
  { status: 'Preparing', title: 'En preparación', action: { path: 'mark-ready', label: 'Listo' } },
  { status: 'ReadyForPickup', title: 'Para recoger', action: { path: 'complete-pickup', label: 'Entregado' } },
]

export function StoreBoardPage() {
  const queryClient = useQueryClient()
  const orders = useQuery({
    queryKey: ['store-orders'],
    queryFn: () => api<OrderSummary[]>('/api/v1/store/orders'),
  })

  const advance = useMutation({
    mutationFn: ({ id, path }: { id: string; path: string }) =>
      api(`/api/v1/store/orders/${id}/${path}`, { method: 'POST' }),
    onSettled: () => queryClient.invalidateQueries({ queryKey: ['store-orders'] }),
  })

  if (orders.isPending) return <p>Cargando panel…</p>
  if (orders.isError) return <p className="error">{orders.error.message}</p>

  return (
    <>
      <span className="error">{advance.error?.message}</span>
      <div className="board">
        {COLUMNS.map((col) => {
          const items = orders.data.filter((o) => o.status === col.status)
          return (
            <section key={col.status}>
              <h3>{col.title} ({items.length})</h3>
              <ul>
                {items.map((o) => (
                  <li key={o.id}>
                    {/* UUIDv7: el principio es el timestamp y se repite; el final distingue. */}
                    <strong>#{o.id.slice(-6)}</strong>
                    <span>{o.items} artículos · {formatMoney(o.total, o.currency)}</span>
                    <small>{formatTime(o.createdAt)}</small>
                    {col.action && (
                      <button
                        disabled={advance.isPending && advance.variables?.id === o.id}
                        onClick={() => advance.mutate({ id: o.id, path: col.action!.path })}
                      >
                        {col.action.label}
                      </button>
                    )}
                  </li>
                ))}
              </ul>
            </section>
          )
        })}
      </div>
    </>
  )
}