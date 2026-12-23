import { useState } from 'react'
import { Link } from 'react-router-dom'
import { Check, ShoppingBag } from 'lucide-react'
import type { Product } from '../types'
import { useCart } from '../context/CartContext'
import { useAuth } from '../context/AuthContext'
import { useLanguage } from '../context/LanguageContext'
import { wishlistService } from '../services/wishlistService'
import { getProductImageUrl } from '../utils/getProductImageUrl'
import toast from 'react-hot-toast'

interface Props {
  product: Product
  showWishlistButton?: boolean
  isPreview?: boolean
}

export function ProductCard({ product, showWishlistButton = true, isPreview = false }: Props) {
  const { addToCart } = useCart()
  const { user } = useAuth()
  const { t, isRTL, formatPrice, translateCategory } = useLanguage()
  const [wished, setWished] = useState(false)
  const [justAdded, setJustAdded] = useState(false)

  const productHref = isPreview ? '/products' : `/products/${product.id}`

  const saveToWishlist = async (e: React.MouseEvent) => {
    e.preventDefault()
    e.stopPropagation()
    if (!user) {
      toast.error(isRTL ? 'سجّل دخولك لحفظ المنتجات في المفضّلة' : 'Sign in to save products to your wishlist')
      return
    }
    try {
      await wishlistService.add(product.id)
      setWished(true)
      toast.success(isRTL ? 'تم الحفظ في المفضّلة' : 'Saved to wishlist')
    } catch {
      toast.error(isRTL ? 'تعذّر حفظ المنتج حالياً' : 'Could not save product')
    }
  }

  const handleQuickAdd = async (e: React.MouseEvent) => {
    e.preventDefault()
    e.stopPropagation()
    if (isPreview || product.stockQuantity <= 0) return
    await addToCart(product.id, 1)
    setJustAdded(true)
    setTimeout(() => setJustAdded(false), 1600)
  }

  const isOut = product.stockQuantity <= 0
  const isLow = product.stockQuantity > 0 && product.stockQuantity <= 5

  return (
    <article className="group relative flex flex-col overflow-hidden rounded-[12px] border border-[#d6dcd8] bg-white transition-all duration-300 hover:-translate-y-1 hover:border-[#b7c2bc] hover:shadow-[0_14px_30px_-14px_rgba(18,33,48,0.16)]">
      {/* Product Photo — 205px height matching Figma 1:43 */}
      <Link to={productHref} className="relative block h-[205px] w-full overflow-hidden bg-[#f8f9f6]">
        {product.imageUrl ? (
          <>
            <img
              src={getProductImageUrl(product.imageUrl)}
              alt={product.name}
              loading="lazy"
              className="h-full w-full object-cover transition-transform duration-500 group-hover:scale-[1.04]"
            />
            {product.imageUrls && product.imageUrls.length > 1 && (
              <img
                src={getProductImageUrl(product.imageUrls[1])}
                alt=""
                loading="lazy"
                aria-hidden="true"
                className="absolute inset-0 h-full w-full object-cover opacity-0 transition-opacity duration-300 group-hover:opacity-100"
              />
            )}
          </>
        ) : (
          <div className="flex h-full w-full items-center justify-center text-[#c8d2d9]">
            <ShoppingBag className="h-12 w-12" />
          </div>
        )}

        {/* Stock Status Pill (only when low or out of stock) */}
        {(isOut || isLow) && !isPreview && (
          <span
            className={`absolute top-[11px] ${
              isRTL ? 'right-[10px]' : 'left-[10px]'
            } rounded-full px-2.5 py-1 text-[11px] font-bold shadow-xs ${
              isOut
                ? 'bg-red-50/95 text-red-700 border border-red-200'
                : 'bg-[#fff1d5]/95 text-[#92540b]'
            }`}
          >
            {isOut ? t('product.out_of_stock') : t('product.low_stock')}
          </span>
        )}
      </Link>

      {/* Circular Floating Wishlist Button — 36x36 at top-left in RTL matching Figma 1:44 */}
      {showWishlistButton && !isPreview && (
        <button
          type="button"
          onClick={saveToWishlist}
          aria-label={(isRTL ? 'حفظ في المفضّلة ' : 'Save to wishlist ') + product.name}
          className={`absolute top-[9px] z-10 flex h-[36px] w-[36px] items-center justify-center rounded-full bg-white shadow-sm transition-transform hover:scale-105 active:scale-95 ${
            isRTL ? 'left-[9px]' : 'right-[9px]'
          } ${wished ? 'ring-2 ring-rose-400 bg-rose-50' : ''}`}
        >
          <img src="/figma-icons/heart-card.svg" alt="" className="block" />
        </button>
      )}

      {/* Card Body — matching Figma 1:47–1:49 */}
      <div className="flex flex-1 flex-col justify-between px-[18px] pt-[14px] pb-[18px]">
        <div>
          <p className="text-[14px] leading-[20px] text-[#52606b]">
            {translateCategory(product.categoryName)}
          </p>

          <Link to={productHref} className="mt-1.5 block">
            <h3
              dir="auto"
              className="font-latin text-[20px] sm:text-[21px] font-bold leading-[27px] text-[#15202c] line-clamp-1 transition-colors group-hover:text-[#204bc2]"
            >
              {product.name}
            </h3>
          </Link>
        </div>

        <div className="mt-3 flex items-center justify-between gap-2">
          <span className="text-[19px] font-bold leading-[27px] text-[#204bc2]">
            {formatPrice(product.price)}
          </span>

          {!isPreview && (
            <button
              type="button"
              onClick={handleQuickAdd}
              disabled={isOut}
              aria-label={`${t('product.add_to_cart')} ${product.name}`}
              className={`inline-flex h-[34px] items-center gap-1.5 rounded-[8px] px-3 text-xs font-bold transition-all ${
                justAdded
                  ? 'bg-[#176240] text-white opacity-100'
                  : isOut
                  ? 'bg-[#eaf0eb] text-[#52606b] opacity-50 cursor-not-allowed'
                  : 'bg-[#122130] text-white opacity-95 sm:opacity-0 sm:group-hover:opacity-100 focus:opacity-100 hover:bg-[#204bc2]'
              }`}
            >
              {justAdded ? (
                <>
                  <Check className="h-3.5 w-3.5" />
                  <span>{isRTL ? 'أُضيف' : 'Added'}</span>
                </>
              ) : (
                <>
                  <ShoppingBag className="h-3.5 w-3.5" />
                  <span>{t('product.quick_add')}</span>
                </>
              )}
            </button>
          )}
        </div>
      </div>
    </article>
  )
}

export function ProductCardSkeleton() {
  return (
    <div
      className="overflow-hidden rounded-[12px] border border-[#d6dcd8] bg-white"
      aria-busy="true"
      aria-label="Loading product"
    >
      <div className="h-[205px] w-full skeleton" />
      <div className="space-y-3 px-[18px] py-[16px]">
        <div className="h-4 w-1/3 rounded skeleton" />
        <div className="h-6 w-3/4 rounded skeleton" />
        <div className="h-5 w-2/5 rounded skeleton" />
      </div>
    </div>
  )
}
