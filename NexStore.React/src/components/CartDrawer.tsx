import { X, ShoppingBag } from 'lucide-react'
import { Link } from 'react-router-dom'
import { useCart } from '../context/CartContext'
import { useAuth } from '../context/AuthContext'
import { useLanguage } from '../context/LanguageContext'
import { getProductImageUrl } from '../utils/getProductImageUrl'

export function CartDrawer() {
  const { cart, cartCount, isLoading, isOpen, closeCart, removeItem, incrementItem, decrementItem } =
    useCart()
  const { user } = useAuth()
  const { t, isRTL, formatPrice, formatCount } = useLanguage()

  return (
    <>
      {isOpen && (
        <div
          className="fixed inset-0 z-40 bg-[#122130]/40 backdrop-blur-[1px] transition-opacity"
          onClick={closeCart}
        />
      )}

      <div
        className={`fixed top-0 ${
          isRTL ? 'left-0' : 'right-0'
        } z-50 flex h-full w-full sm:w-[430px] flex-col bg-[#f8f9f6] shadow-2xl transition-transform duration-300 ${
          isOpen ? 'translate-x-0' : isRTL ? '-translate-x-full' : 'translate-x-full'
        }`}
      >
        {/* Header */}
        <div className="flex items-center justify-between border-b border-[#d6dcd8] bg-white px-6 py-4">
          <div className="flex items-center gap-2.5">
            <img src="/figma-icons/bag.svg" alt="" className="block" />
            <h2 className="text-lg font-bold text-[#15202c]">
              {t('cart.title')}
              {cartCount > 0 && (
                <span className="mx-2 text-sm font-normal text-[#52606b]">
                  ({formatCount(cartCount)} {t('cart.items_count')})
                </span>
              )}
            </h2>
          </div>
          <button
            onClick={closeCart}
            aria-label="Close cart"
            className="flex h-8 w-8 items-center justify-center rounded-[8px] text-[#52606b] hover:bg-[#eaf0eb] hover:text-[#15202c] transition-colors"
          >
            <X className="h-5 w-5" />
          </button>
        </div>

        {/* Cart items */}
        <div className="flex-1 overflow-y-auto px-5 py-4 space-y-3">
          {!user ? (
            <div className="flex h-full flex-col items-center justify-center gap-4 text-center">
              <ShoppingBag className="h-14 w-14 text-[#c8d2d9]" />
              <p className="font-medium text-[#52606b]">{t('cart.login_prompt')}</p>
              <Link to="/login" onClick={closeCart} className="btn-primary">
                {t('cart.btn_login')}
              </Link>
            </div>
          ) : isLoading ? (
            <div className="space-y-3">
              {[1, 2, 3].map((i) => (
                <div key={i} className="flex gap-3 rounded-[12px] border border-[#d6dcd8] bg-white p-3.5">
                  <div className="h-16 w-16 rounded-[8px] skeleton" />
                  <div className="flex-1 space-y-2">
                    <div className="h-4 w-3/4 rounded skeleton" />
                    <div className="h-3 w-1/2 rounded skeleton" />
                  </div>
                </div>
              ))}
            </div>
          ) : !cart || cart.items.length === 0 ? (
            <div className="flex h-full flex-col items-center justify-center gap-4 text-center">
              <ShoppingBag className="h-14 w-14 text-[#c8d2d9]" />
              <p className="font-medium text-[#52606b]">{t('cart.empty')}</p>
              <Link to="/products" onClick={closeCart} className="btn-primary">
                {t('cart.browse')}
              </Link>
            </div>
          ) : (
            cart.items.map((item) => (
              <div
                key={item.id}
                className="rounded-[12px] border border-[#d6dcd8] bg-white p-4 transition-colors"
              >
                <div className="flex items-start gap-3.5">
                  <div className="h-16 w-16 shrink-0 overflow-hidden rounded-[8px] bg-[#f8f9f6]">
                    {item.productImg && (
                      <img
                        src={getProductImageUrl(item.productImg)}
                        alt={item.productName}
                        className="h-full w-full object-cover"
                      />
                    )}
                  </div>

                  <div className="min-w-0 flex-1">
                    <p className="font-latin text-[16px] font-bold text-[#15202c] truncate">
                      {item.productName}
                    </p>
                    <p className="mt-1 text-[15px] font-bold text-[#204bc2]">
                      {formatPrice(item.productPrice * item.count)}
                    </p>
                  </div>
                </div>

                <div className="mt-3 pt-3 border-t border-[#eaf0eb] flex items-center justify-between">
                  <div className="inline-flex h-[36px] items-center rounded-[8px] border border-[#d6dcd8] bg-white">
                    <button
                      type="button"
                      onClick={() => incrementItem(item.id)}
                      disabled={item.count >= item.stockQuantity}
                      className="flex h-full w-9 items-center justify-center hover:bg-[#f8f9f6] disabled:opacity-40"
                    >
                      <img src="/figma-icons/plus.svg" alt="" className="block" />
                    </button>
                    <span className="min-w-8 text-center text-sm font-bold text-[#15202c]">
                      {formatCount(item.count)}
                    </span>
                    <button
                      type="button"
                      onClick={() => decrementItem(item.id)}
                      className="flex h-full w-9 items-center justify-center hover:bg-[#f8f9f6]"
                    >
                      <img src="/figma-icons/minus.svg" alt="" className="block" />
                    </button>
                  </div>

                  <button
                    type="button"
                    onClick={() => removeItem(item.id)}
                    aria-label="Remove item"
                    className="flex h-8 w-8 items-center justify-center rounded-[8px] hover:bg-red-50 transition-colors"
                  >
                    <img src="/figma-icons/trash.svg" alt="" className="block" />
                  </button>
                </div>
              </div>
            ))
          )}
        </div>

        {/* Footer */}
        {user && cart && cart.items.length > 0 && (
          <div className="border-t border-[#d6dcd8] bg-white px-6 py-4 space-y-3">
            <div className="flex items-center justify-between text-sm text-[#52606b]">
              <span>{t('cart.shipping')}</span>
              <span className="font-bold text-[#176240]">{t('cart.free')}</span>
            </div>
            <div className="flex items-center justify-between text-[20px] font-bold text-[#15202c]">
              <span>{t('cart.total')}</span>
              <span className="text-[#204bc2]">{formatPrice(cart.totalPrice)}</span>
            </div>
            <Link
              to="/checkout"
              onClick={closeCart}
              className="inline-flex h-[48px] w-full items-center justify-between rounded-[8px] bg-[#122130] px-5 text-[16px] font-bold text-white hover:bg-[#1a3046] transition-colors"
            >
              <span className="flex-1 text-center">{t('cart.checkout')}</span>
              <img
                src="/figma-icons/arrow-left-light.svg"
                alt=""
                className={`block shrink-0 ${isRTL ? '' : 'rotate-180'}`}
              />
            </Link>
            <div className="flex items-center justify-between pt-1 text-sm font-bold">
              <Link
                to="/cart"
                onClick={closeCart}
                className="text-[#204bc2] hover:underline"
              >
                {t('cart.view_full')}
              </Link>
              <button
                type="button"
                onClick={closeCart}
                className="text-[#52606b] hover:text-[#15202c]"
              >
                {t('cart.continue')}
              </button>
            </div>
          </div>
        )}
      </div>
    </>
  )
}
