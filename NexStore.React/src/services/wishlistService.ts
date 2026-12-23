import api from './api'
import type { Product } from '../types'

export const wishlistService = {
  get: () => api.get<Product[]>('/wishlist').then((r) => r.data),
  add: (productId: number) => api.post(`/wishlist/${productId}`),
  remove: (productId: number) => api.delete(`/wishlist/${productId}`),
}
