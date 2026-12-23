import api from './api'
import type { CartDto, CheckoutDto, PaymentResponse } from '../types'

export const cartService = {
  get: () =>
    api.get<CartDto>('/carts').then((r) => r.data),

  add: (productId: number, count = 1) =>
    api.post('/carts/add', null, { params: { productId, count } }),

  increment: (cartId: number) =>
    api.patch<number>(`/carts/increment/${cartId}`).then((r) => r.data),

  decrement: (cartId: number) =>
    api.patch<number>(`/carts/decrement/${cartId}`).then((r) => r.data),

  remove: (cartId: number) =>
    api.delete(`/carts/${cartId}`),

  checkout: (dto: CheckoutDto) =>
    api.post<PaymentResponse>('/carts/checkout', dto).then((r) => r.data),

  cancelCheckout: (orderId: number) => api.post(`/carts/cancel/${orderId}`),
  confirmCheckout: (orderId: number) => api.post(`/carts/confirm/${orderId}`),
}
