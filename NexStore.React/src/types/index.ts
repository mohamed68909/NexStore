// ── Product types ────────────────────────────────────────────────────────────
export interface Product {
  id: number
  name: string
  description: string
  price: number
  stockQuantity: number
  imageUrl: string
  imageUrls?: string[]
  categoryId: number
  categoryName: string
  isApproved?: boolean
}

export interface SellerProfile {
  id: number
  businessName: string
  description: string
  status: 'Pending' | 'Approved' | 'Rejected' | string
  createdAt: string
  contactName: string
  contactEmail: string
}

export interface PagedProducts {
  items: Product[]
  totalCount: number
  pageNumber: number
  pageSize: number
  totalPages: number
}

// ── Category types ───────────────────────────────────────────────────────────
export interface Category {
  id: number
  name: string
}

// ── Auth / User types ────────────────────────────────────────────────────────
export interface UserDto {
  id: string
  name: string
  email: string
  token: string
}

export interface OtpChallengeDto {
  requiresOtp: boolean
  email: string
  devOtp?: string
}

export interface UserProfile {
  id: string
  name: string
  email: string
  phoneNumber?: string
  address: string
  city: string
}

export interface RegisterDto {
  name: string
  email: string
  password: string
  address: string
  city: string
  phoneNumber: string
}

export interface LoginDto {
  email: string
  password: string
}

// ── Cart types ────────────────────────────────────────────────────────────────
export interface CartItem {
  id: number
  productId: number
  productName: string
  productPrice: number
  productImg: string
  stockQuantity: number
  count: number
}

export interface CartDto {
  items: CartItem[]
  totalPrice: number
}

export interface CheckoutDto {
  name: string
  address: string
  city: string
  phoneNumber: string
  successUrl: string
  cancelUrl: string
}

export interface PaymentResponse {
  sessionId: string
  paymentUrl: string
  orderId: number
}

// ── Order types ───────────────────────────────────────────────────────────────
export interface OrderHeader {
  id: number
  orderDate: string
  totalPrice: number
  orderStatus: string
  paymentStatus: string
  name: string
  city: string
}

export interface OrderDetail {
  productName: string
  price: number
  count: number
}

export interface OrderFull {
  header: OrderHeader
  details: OrderDetail[]
}

// ── API response wrapper ──────────────────────────────────────────────────────
export interface ApiError {
  message: string
  status?: number
}
