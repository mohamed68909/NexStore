import api from './api'

export interface ProductReview {
  id: number
  rating: number
  title: string
  comment: string
  customerName: string
  createdAt: string
  verifiedPurchase: boolean
}

export interface ProductReviewList {
  items: ProductReview[]
  totalCount: number
  averageRating: number
  pageNumber: number
  pageSize: number
}

export interface ReviewEligibility {
  hasPurchased: boolean
  canReview: boolean
  myReviewStatus: string | null
}

export const reviewService = {
  getForProduct: (productId: number) =>
    api.get<ProductReviewList>(`/products/${productId}/reviews`).then((response) => response.data),

  getEligibility: (productId: number) =>
    api.get<ReviewEligibility>(`/products/${productId}/reviews/eligibility`).then((response) => response.data),

  submit: (productId: number, rating: number, title: string, comment: string) =>
    api.post(`/products/${productId}/reviews`, { rating, title, comment }),
}
