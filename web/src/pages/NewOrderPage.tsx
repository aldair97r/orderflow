import { zodResolver } from '@hookform/resolvers/zod'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useRef } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { useNavigate } from 'react-router'
import { z } from 'zod'
import { api } from '../api/client'
import type { Product } from '../api/types'
import { formatMoney, STORE_ID } from '../lib/format'

const schema = z.object({
  lines: z.array(
    z.object({
      productId: z.string(),
      quantity: z.number({ error: 'Pon un número' }).int('Sin decimales').min(0, 'Mínimo 0').max(20, 'Máximo 20'),
    }),
  ),
})

type OrderFormValues = z.infer<typeof schema>

export function NewOrderPage() {
  const products = useQuery({
    queryKey: ['products'],
    queryFn: () => api<Product[]>('/api/v1/products'),
    staleTime: 5 * 60_000,
  })

  if (products.isPending) return <p>Cargando catálogo…</p>
  if (products.isError) return <p className="error">{products.error.message}</p>
  return <OrderForm products={products.data} />
}

function OrderForm({ products }: { products: Product[] }) {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  // Idempotency-Key ligada al CONTENIDO: el mismo pedido usa la misma clave (un doble clic o un
  // reintento tras un timeout no duplica). Un pedido distinto usa una clave nueva (si no, 422).
  const attempt = useRef<{ body: string; key: string } | null>(null)

  const { register, handleSubmit, control, setError, formState: { errors } } = useForm<OrderFormValues>({
    resolver: zodResolver(schema),
    defaultValues: { lines: products.map((p) => ({ productId: p.id, quantity: 0 })) },
  })
  const lines = useWatch({ control, name: 'lines' })

  const placeOrder = useMutation({
    mutationFn: (body: string) => {
      if (attempt.current?.body !== body) attempt.current = { body, key: crypto.randomUUID() }
      const key = attempt.current.key
      return api<{ orderId: string }>('/api/v1/orders', { method: 'POST', body, headers: { 'Idempotency-Key': key } })
    },
    onSuccess: () => {
      attempt.current = null
      void queryClient.invalidateQueries({ queryKey: ['orders'] })
      void navigate('/orders')
    },
  })

  const total = products.reduce((sum, p, i) => {
    const q = lines[i]?.quantity
    return sum + p.price * (Number.isFinite(q) ? q : 0)
  }, 0)

  const onSubmit = (values: OrderFormValues) => {
    const chosen = values.lines.filter((l) => l.quantity > 0)
    if (chosen.length === 0) {
      setError('root', { message: 'Añade al menos un producto.' })
      return
    }
    placeOrder.mutate(JSON.stringify({ storeId: STORE_ID, lines: chosen }))
  }

  return (
    <form className="card" onSubmit={handleSubmit(onSubmit)}>
      <h2>Nuevo pedido</h2>
      <table>
        <thead>
          <tr><th>Producto</th><th>Precio</th><th>Cantidad</th></tr>
        </thead>
        <tbody>
          {products.map((p, i) => (
            <tr key={p.id}>
              <td>{p.name}</td>
              <td>{formatMoney(p.price, p.currency)}</td>
              <td>
                <input type="number" min={0} max={20} {...register(`lines.${i}.quantity`, { valueAsNumber: true })} />
                <span className="error"> {errors.lines?.[i]?.quantity?.message}</span>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
      <div className="row">
        <strong>Total: {formatMoney(total, products[0]?.currency ?? 'EUR')}</strong>
        <button disabled={placeOrder.isPending}>{placeOrder.isPending ? 'Enviando…' : 'Hacer pedido'}</button>
      </div>
      <span className="error">{errors.root?.message ?? placeOrder.error?.message}</span>
    </form>
  )
}