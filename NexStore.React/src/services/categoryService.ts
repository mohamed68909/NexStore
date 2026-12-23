import api from './api'
import type { Category } from '../types'

export const categoryService = {
  getAll: () =>
    api.get<Category[]>('/categories').then((r) => r.data),

  getById: (id: number) =>
    api.get<Category>(`/categories/${id}`).then((r) => r.data),
}
