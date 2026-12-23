import api from './api'
import type { Product, SellerProfile } from '../types'

export const sellerService = {
  getMine: async (): Promise<SellerProfile | null> => {
    try {
      return (await api.get<SellerProfile>('/sellers/me')).data
    } catch (error: any) {
      if (error.response?.status === 404) return null
      throw error
    }
  },

  apply: (businessName: string, description: string) =>
    api.post<SellerProfile>('/sellers/apply', { businessName, description }).then((r) => r.data),

  getProducts: () => api.get<Product[]>('/sellers/products').then((r) => r.data),

  addProduct: (form: FormData) => api.post<Product>('/sellers/products', form, {
    headers: { 'Content-Type': 'multipart/form-data' },
  }).then((r) => r.data),
}
