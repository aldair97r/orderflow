export type Role = 'Customer' | 'StoreManager'

export type OrderStatus =
  | 'Pending' | 'Confirmed' | 'Rejected' | 'Preparing' | 'ReadyForPickup' | 'Completed' | 'Cancelled'

export interface Product {
  id: string
  name: string
  price: number
  currency: string
}

export interface OrderSummary {
  id: string
  storeId: string
  status: OrderStatus
  total: number
  currency: string
  items: number
  createdAt: string
}

export interface OrderChangedNotification {
  orderId: string
  storeId: string
  status: OrderStatus
  occurredAt: string
}

export interface ProblemDetails {
  title?: string
  detail?: string
  status?: number
  code?: string
  traceId?: string
  errors?: Record<string, string[]>
}