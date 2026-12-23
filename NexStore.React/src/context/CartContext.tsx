import {
  createContext,
  useContext,
  useState,
  useCallback,
  useEffect,
  type ReactNode,
} from 'react'
import type { CartDto } from '../types'
import { cartService } from '../services/cartService'
import { useAuth } from './AuthContext'
import toast from 'react-hot-toast'

interface CartContextValue {
  cart: CartDto | null
  cartCount: number
  isLoading: boolean
  isOpen: boolean
  openCart: () => void
  closeCart: () => void
  fetchCart: () => Promise<void>
  addToCart: (productId: number, count?: number) => Promise<void>
  removeItem: (cartId: number) => Promise<void>
  incrementItem: (cartId: number) => Promise<void>
  decrementItem: (cartId: number) => Promise<void>
}

const CartContext = createContext<CartContextValue | null>(null)

export function CartProvider({ children }: { children: ReactNode }) {
  const { user } = useAuth()
  const [cart, setCart] = useState<CartDto | null>(null)
  const [isLoading, setIsLoading] = useState(false)
  const [isOpen, setIsOpen] = useState(false)

  const fetchCart = useCallback(async () => {
    if (!user) { setCart(null); return }
    try {
      setIsLoading(true)
      const data = await cartService.get()
      setCart(data)
    } catch {
      // Silently fail — cart might be empty
      setCart({ items: [], totalPrice: 0 })
    } finally {
      setIsLoading(false)
    }
  }, [user])

  useEffect(() => { fetchCart() }, [fetchCart])

  const addToCart = useCallback(async (productId: number, count = 1) => {
    if (!user) { toast.error('Please login first'); return }
    try {
      await cartService.add(productId, count)
      await fetchCart()
      toast.success('Added to cart!')
      setIsOpen(true)
    } catch (error: any) {
      toast.error(error.response?.data ?? 'Failed to add to cart')
    }
  }, [user, fetchCart])

  const removeItem = useCallback(async (cartId: number) => {
    try {
      await cartService.remove(cartId)
      await fetchCart()
    } catch {
      toast.error('Failed to remove item')
    }
  }, [fetchCart])

  const incrementItem = useCallback(async (cartId: number) => {
    try {
      await cartService.increment(cartId)
      await fetchCart()
    } catch {
      toast.error('No more stock is available for this product.')
    }
  }, [fetchCart])

  const decrementItem = useCallback(async (cartId: number) => {
    try {
      await cartService.decrement(cartId)
      await fetchCart()
    } catch {
      toast.error('Failed to update cart')
    }
  }, [fetchCart])

  const cartCount = cart?.items.reduce((sum, i) => sum + i.count, 0) ?? 0

  return (
    <CartContext.Provider
      value={{
        cart,
        cartCount,
        isLoading,
        isOpen,
        openCart: () => setIsOpen(true),
        closeCart: () => setIsOpen(false),
        fetchCart,
        addToCart,
        removeItem,
        incrementItem,
        decrementItem,
      }}
    >
      {children}
    </CartContext.Provider>
  )
}

export function useCart() {
  const ctx = useContext(CartContext)
  if (!ctx) throw new Error('useCart must be used within CartProvider')
  return ctx
}
