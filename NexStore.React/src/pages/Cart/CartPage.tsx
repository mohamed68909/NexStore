import { Link } from 'react-router-dom'
import { ShoppingBag } from 'lucide-react'
import { useCart } from '../../context/CartContext'
import { useLanguage } from '../../context/LanguageContext'
import { getProductImageUrl } from '../../utils/getProductImageUrl'

export default function CartPage() {
  const { cart, isLoading, removeItem, incrementItem, decrementItem } = useCart()
  const { t, isRTL, formatPrice, formatCount } = useLanguage()

  return (
    <div className="nx-container pt-6 pb-12">
      {/* Breadcrumb (Figma 1:359) */}
      <nav className="flex items-center gap-2.5 text-[15px] text-[#52606b] mb-3" aria-label="Breadcrumb">
        <Link to="/" className="hover:text-[#15202c] transition-colors">
          {t('product.home')}
        </Link>
        <span>/</span>
        <span>{t('cart.title')}</span>
      </nav>

      <h1 className="text-[36px] sm:text-[49px] font-bold leading-[1.35] text-[#15202c] mb-7">
        {t('cart.title')}
      </h1>

      {isLoading ? (
        <div className="grid lg:grid-cols-[1fr_460px] gap-6">
          <div className="h-44 rounded-[12px] skeleton" />
          <div className="h-72 rounded-[12px] skeleton" />
        </div>
      ) : !cart || cart.items.length === 0 ? (
        <div className="flex flex-col items-center justify-center rounded-[14px] border border-[#d6dcd8] bg-white py-20 px-6 text-center gap-4">
          <ShoppingBag className="h-14 w-14 text-[#c8d2d9]" />
          <h2 className="text-xl font-bold text-[#15202c]">{t('cart.empty')}</h2>
          <Link to="/products" className="btn-primary">
            {t('cart.browse')}
          </Link>
        </div>
      ) : (
        <div className="grid grid-cols-1 lg:grid-cols-[1fr_460px] gap-6 items-start">
          {/* Items Column (Right in RTL matching Figma 573/media_0.png) */}
          <div className="space-y-4">
            {cart.items.map((item) => (
              <article
                key={item.id}
                className="rounded-[12px] border border-[#d6dcd8] bg-white p-5"
              >
                <div className="flex items-center gap-4">
                  <Link
                    to={`/products/${item.productId}`}
                    className="h-[78px] w-[78px] shrink-0 overflow-hidden rounded-[8px] bg-[#f8f9f6]"
                  >
                    {item.productImg && (
                      <img
                        src={getProductImageUrl(item.productImg)}
                        alt={item.productName}
                        className="h-full w-full object-cover"
                      />
                    )}
                  </Link>

                  <div className="min-w-0 flex-1">
                    <Link
                      to={`/products/${item.productId}`}
                      className="font-latin text-[20px] font-bold text-[#15202c] hover:text-[#204bc2] block truncate"
                    >
                      {item.productName}
                    </Link>
                    <p className="mt-1 text-[14px] text-[#52606b]">
                      {item.count === 1
                        ? t('cart.one_piece')
                        : `${formatCount(item.count)} ${t('cart.pieces')}`}{' '}
                      · {formatPrice(item.productPrice)}
                    </p>
                  </div>
                </div>

                <div className="mt-4 pt-4 border-t border-[#d6dcd8] flex items-center justify-between">
                  <div className="inline-flex h-[40px] items-center rounded-[8px] border border-[#d6dcd8] bg-white">
                    <button
                      type="button"
                      onClick={() => incrementItem(item.id)}
                      disabled={item.count >= item.stockQuantity}
                      className="flex h-full w-10 items-center justify-center hover:bg-[#f8f9f6] disabled:opacity-40"
                    >
                      <img src="/figma-icons/plus.svg" alt="" className="block" />
                    </button>
                    <span className="min-w-10 text-center text-[15px] font-bold text-[#15202c]">
                      {formatCount(item.count)}
                    </span>
                    <button
                      type="button"
                      onClick={() => decrementItem(item.id)}
                      className="flex h-full w-10 items-center justify-center hover:bg-[#f8f9f6]"
                    >
                      <img src="/figma-icons/minus.svg" alt="" className="block" />
                    </button>
                  </div>

                  <button
                    type="button"
                    onClick={() => removeItem(item.id)}
                    aria-label="Remove item"
                    className="flex h-9 w-9 items-center justify-center rounded-[8px] hover:bg-red-50 transition-colors"
                  >
                    <img src="/figma-icons/trash.svg" alt="" className="block" />
                  </button>
                </div>
              </article>
            ))}
          </div>

          {/* Summary Card (Left in RTL matching Figma 573/media_0.png) */}
          <div>
            <div className="rounded-[12px] border border-[#d6dcd8] bg-white p-6 space-y-4">
              <h2 className="text-[24px] font-bold text-[#15202c]">{t('cart.summary')}</h2>

              <div className="space-y-3 pt-1">
                <div className="flex items-center justify-between text-[16px]">
                  <span className="text-[#52606b]">{t('cart.subtotal')}</span>
                  <span className="font-bold text-[#15202c]">{formatPrice(cart.totalPrice)}</span>
                </div>
                <div className="flex items-center justify-between text-[16px]">
                  <span className="text-[#52606b]">{t('cart.shipping')}</span>
                  <span className="font-bold text-[#176240]">{t('cart.free')}</span>
                </div>
              </div>

              <div className="border-t border-[#d6dcd8] pt-4 flex items-center justify-between">
                <span className="text-[24px] font-bold text-[#15202c]">{t('cart.total')}</span>
                <span className="text-[24px] font-bold text-[#204bc2]">
                  {formatPrice(cart.totalPrice)}
                </span>
              </div>

              <Link
                to="/checkout"
                className="mt-2 inline-flex h-[52px] w-full items-center justify-between rounded-[8px] bg-[#122130] px-5 text-[17px] font-bold text-white hover:bg-[#1a3046] transition-colors"
              >
                <span className="flex-1 text-center">{t('cart.checkout')}</span>
                <img
                  src="/figma-icons/arrow-left-light.svg"
                  alt=""
                  className={`block shrink-0 ${isRTL ? '' : 'rotate-180'}`}
                />
              </Link>
            </div>

            <Link
              to="/products"
              className="mt-5 block text-center text-[16px] font-bold text-[#204bc2] hover:underline"
            >
              {t('cart.continue')}
            </Link>
          </div>
        </div>
      )}
    </div>
  )
}
