import api from './api'
import type { OrderHeader, OrderFull } from '../types'

export const orderService = {
  getAll: () =>
    api.get<OrderHeader[]>('/orders').then((r) => r.data),

  getById: (id: number) =>
    api.get<OrderFull>(`/orders/${id}`).then((r) => r.data),
}
