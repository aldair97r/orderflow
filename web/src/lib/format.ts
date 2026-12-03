import type { OrderStatus } from '../api/types'

// Solo hay una tienda sembrada. En un sistema real vendría de un selector de tienda.
export const STORE_ID = '0195a1b2-0000-7000-8000-0000000000a1'

export const formatMoney = (amount: number, currency: string) =>
  new Intl.NumberFormat('es-ES', { style: 'currency', currency }).format(amount)

export const formatTime = (iso: string) =>
  new Date(iso).toLocaleString('es-ES', { dateStyle: 'short', timeStyle: 'short' })

export const STATUS_LABEL: Record<OrderStatus, string> = {
  Pending: 'Pendiente',
  Confirmed: 'Confirmado',
  Rejected: 'Rechazado',
  Preparing: 'En preparación',
  ReadyForPickup: 'Listo para recoger',
  Completed: 'Entregado',
  Cancelled: 'Cancelado',
}