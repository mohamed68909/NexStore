import { useEffect, useState } from 'react'
import { Heart, Trash2 } from 'lucide-react'
import toast from 'react-hot-toast'
import { ProductCard } from '../../components/ProductCard'
import { wishlistService } from '../../services/wishlistService'
import type { Product } from '../../types'

export default function WishlistPage() {
  const [products, setProducts] = useState<Product[]>([])
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    wishlistService.get()
      .then(setProducts)
      .catch(() => toast.error('Could not load your wishlist.'))
      .finally(() => setLoading(false))
  }, [])

  const remove = async (productId: number) => {
    try {
      await wishlistService.remove(productId)
      setProducts((current) => current.filter((product) => product.id !== productId))
      toast.success('Removed from wishlist.')
    } catch {
      toast.error('Could not remove this product.')
    }
  }

  return (
    <main className="mx-auto max-w-7xl px-4 py-10 sm:px-6 lg:px-8">
      <div className="mb-8 flex items-center gap-3">
        <Heart className="h-7 w-7 fill-rose-500 text-rose-500" />
        <div><h1 className="text-3xl font-bold text-gray-900">My Wishlist</h1><p className="mt-1 text-gray-500">{products.length} saved {products.length === 1 ? 'product' : 'products'}</p></div>
      </div>

      {loading ? <p className="py-16 text-center text-gray-500">Loading wishlist…</p> : products.length === 0 ? (
        <div className="rounded-2xl bg-gray-50 px-6 py-16 text-center"><Heart className="mx-auto mb-4 h-10 w-10 text-gray-300"/><h2 className="text-xl font-semibold text-gray-900">Your wishlist is empty</h2><p className="mt-2 text-gray-500">Save products you want to find again later.</p></div>
      ) : (
        <div className="grid grid-cols-2 gap-4 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4">
          {products.map((product) => <div key={product.id} className="relative">
            <ProductCard product={product} showWishlistButton={false} />
            <button onClick={() => remove(product.id)} aria-label={`Remove ${product.name} from wishlist`} className="absolute right-3 top-3 z-10 rounded-full bg-white/95 p-2 text-rose-600 shadow hover:bg-rose-50"><Trash2 className="h-4 w-4"/></button>
          </div>)}
        </div>
      )}
    </main>
  )
}
