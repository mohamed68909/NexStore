import api from './api'
import type { PagedProducts, Product } from '../types'

export const productService = {
  getAll: (page = 1, pageSize = 12, sortBy?: string, sortDesc = false) =>
    api.get<PagedProducts>('/products', {
      params: { page, pageSize, sortBy, sortDesc },
    }).then((r) => r.data),

  getById: (id: number) =>
    api.get<Product>(`/products/${id}`).then((r) => r.data),

  getByCategory: (categoryId: number, page = 1, pageSize = 12) =>
    api.get<PagedProducts>(`/products/category/${categoryId}`, {
      params: { page, pageSize },
    }).then((r) => r.data),

  search: (q: string, page = 1, pageSize = 12, categoryId?: number) =>
    api.get<PagedProducts>('/products/search', {
      params: { q, page, pageSize, categoryId },
    }).then((r) => r.data),
}
