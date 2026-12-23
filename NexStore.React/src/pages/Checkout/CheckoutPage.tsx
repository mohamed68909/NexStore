import { useEffect, useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { CreditCard, MapPin, Phone, User, ArrowLeft, ArrowRight } from 'lucide-react'
import { useCart } from '../../context/CartContext'
import { useAuth } from '../../context/AuthContext'
import { useLanguage } from '../../context/LanguageContext'
import { cartService } from '../../services/cartService'
import toast from 'react-hot-toast'
import { getProductImageUrl } from '../../utils/getProductImageUrl'

export default function CheckoutPage() {
  const { cart, fetchCart } = useCart()
  const { user } = useAuth()
  const { t, isRTL, formatPrice } = useLanguage()
  const navigate = useNavigate()
  const [searchParams, setSearchParams] = useSearchParams()

  const [form, setForm] = useState({
    name: user?.name ?? '',
    address: '',
    city: '',
    phoneNumber: '',
  })
  const [isLoading, setIsLoading] = useState(false)

  useEffect(() => {
    const orderId = Number(searchParams.get('orderId'))
    if (searchParams.get('payment') !== 'cancelled' || !Number.isInteger(orderId) || orderId < 1) return

    cartService.cancelCheckout(orderId)
      .then(async () => {
        toast.success(isRTL ? 'تم إلغاء عملية الدفع واسترجاع المنتجات المحجوزة.' : 'Checkout cancelled. Reserved stock has been released.')
        await fetchCart()
      })
      .catch(() => toast.error(isRTL ? 'تعذر إلغاء الحجز حالياً، ستنتهي صلاحيته تلقائياً.' : 'Could not release this reservation yet. It will expire automatically.'))
      .finally(() => setSearchParams({}, { replace: true }))
  }, [searchParams, setSearchParams, fetchCart, isRTL])

  if (!cart || cart.items.length === 0) {
    return (
      <div className="flex flex-col items-center justify-center py-32 gap-4 text-center max-w-md mx-auto px-4">
        <div className="text-6xl">🛒</div>
        <h2 className="text-2xl font-bold text-gray-900">{t('checkout.empty_cart')}</h2>
        <p className="text-gray-500">{t('checkout.empty_cart_sub')}</p>
        <Link to="/products" className="btn-primary">{t('cart.browse')}</Link>
      </div>
    )
  }

  const handleCheckout = async (e: React.FormEvent) => {
    e.preventDefault()
    setIsLoading(true)
    try {
      const origin = window.location.origin
      const result = await cartService.checkout({
        ...form,
        successUrl: `${origin}/orders?payment=success`,
        cancelUrl: `${origin}/checkout?payment=cancelled`,
      })
      // Redirect to Stripe payment page
      window.location.href = result.paymentUrl
    } catch (err: any) {
      toast.error(err?.response?.data?.message || (isRTL ? 'فشلت معالجة الطلب، يرجى المحاولة لاحقاً.' : 'Checkout failed. Please try again.'))
    } finally {
      setIsLoading(false)
    }
  }

  const BackIcon = isRTL ? ArrowRight : ArrowLeft

  return (
    <div className="max-w-6xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
      <div className="flex items-center gap-3 mb-8">
        <button onClick={() => navigate(-1)} className="btn-ghost" aria-label="Go back">
          <BackIcon className="w-4 h-4" />
        </button>
        <h1 className="text-3xl font-bold text-gray-900">{t('checkout.title')}</h1>
      </div>

      <div className="grid lg:grid-cols-[1fr_400px] gap-8 items-start">
        {/* ── Shipping Form ── */}
        <form onSubmit={handleCheckout} className="card p-6 space-y-6 bg-white">
          <h2 className="text-lg font-semibold text-gray-900 flex items-center gap-2">
            <MapPin className="w-5 h-5 text-blue-600" />
            {t('checkout.shipping_info')}
          </h2>

          <div className="space-y-4">
            <div>
              <label className="block text-sm font-medium text-gray-700 mb-1.5">{t('checkout.full_name')}</label>
              <div className="relative">
                <User className={`absolute top-1/2 -translate-y-1/2 w-4 h-4 text-gray-400 ${isRTL ? 'right-3.5' : 'left-3.5'}`} />
                <input
                  type="text" required maxLength={100}
                  value={form.name}
                  onChange={(e) => setForm({ ...form, name: e.target.value })}
                  placeholder={isRTL ? 'أحمد محمد' : 'John Doe'}
                  className={`input ${isRTL ? 'pr-11 pl-4' : 'pl-11 pr-4'}`}
                />
              </div>
            </div>

            <div>
              <label className="block text-sm font-medium text-gray-700 mb-1.5">{t('checkout.phone')}</label>
              <div className="relative">
                <Phone className={`absolute top-1/2 -translate-y-1/2 w-4 h-4 text-gray-400 ${isRTL ? 'right-3.5' : 'left-3.5'}`} />
                <input
                  type="tel" required maxLength={20}
                  value={form.phoneNumber}
                  onChange={(e) => setForm({ ...form, phoneNumber: e.target.value })}
                  placeholder={isRTL ? '01012345678' : '+1 234 567 8900'}
                  className={`input ${isRTL ? 'pr-11 pl-4' : 'pl-11 pr-4'}`}
                />
              </div>
            </div>

            <div>
              <label className="block text-sm font-medium text-gray-700 mb-1.5">{t('checkout.city')}</label>
              <input
                type="text" required maxLength={100}
                value={form.city}
                onChange={(e) => setForm({ ...form, city: e.target.value })}
                placeholder={isRTL ? 'القاهرة' : 'Cairo'}
                className="input"
              />
            </div>

            <div>
              <label className="block text-sm font-medium text-gray-700 mb-1.5">{t('checkout.address')}</label>
              <input
                type="text" required maxLength={200}
                value={form.address}
                onChange={(e) => setForm({ ...form, address: e.target.value })}
                placeholder={isRTL ? 'شارع التحرير، الدقي، عمارة 15' : '123 Street, District'}
                className="input"
              />
            </div>
          </div>

          <div className="pt-4 border-t border-gray-100">
            <div className="flex items-center gap-2 text-sm text-gray-500 mb-4">
              <CreditCard className="w-4 h-4 text-blue-600 shrink-0" />
              <span>{t('checkout.stripe_note')}</span>
            </div>
            <button
              type="submit"
              disabled={isLoading}
              className="btn-primary w-full py-4 text-base font-bold shadow-lg hover:shadow-xl hover:-translate-y-0.5 transition-all"
            >
              {isLoading ? (
                <span className="flex items-center justify-center gap-2">
                  <span className="w-4 h-4 border-2 border-white border-t-transparent rounded-full animate-spin" />
                  {t('checkout.processing')}
                </span>
              ) : (
                `${t('checkout.btn_pay')} (${formatPrice(cart.totalPrice)})`
              )}
            </button>
          </div>
        </form>

        {/* ── Order Summary ── */}
        <div className="card p-6 space-y-4 bg-white">
          <h2 className="text-lg font-semibold text-gray-900">{isRTL ? 'ملخص الطلب' : 'Order Summary'}</h2>

          <div className="space-y-3 max-h-80 overflow-y-auto">
            {cart.items.map((item) => (
              <div key={item.id} className="flex items-center gap-3">
                <div className="w-12 h-12 rounded-lg bg-gray-100 overflow-hidden shrink-0">
                  {item.productImg && (
                    <img
                      src={getProductImageUrl(item.productImg)}
                      alt={item.productName}
                      className="w-full h-full object-cover"
                    />
                  )}
                </div>
                <div className="flex-1 min-w-0">
                  <p className="text-sm font-medium text-gray-900 truncate">{item.productName}</p>
                  <p className="text-xs text-gray-500">{isRTL ? 'الكمية:' : 'Qty:'} {item.count}</p>
                </div>
                <span className="text-sm font-semibold text-gray-900 shrink-0">
                  {formatPrice(item.productPrice * item.count)}
                </span>
              </div>
            ))}
          </div>

          <div className="border-t border-gray-100 pt-4 space-y-2">
            <div className="flex justify-between text-sm text-gray-600">
              <span>{isRTL ? 'المجموع الفرعي' : 'Subtotal'}</span>
              <span>{formatPrice(cart.totalPrice)}</span>
            </div>
            <div className="flex justify-between text-sm text-gray-600">
              <span>{isRTL ? 'الشحن' : 'Shipping'}</span>
              <span className="text-green-600 font-medium">{isRTL ? 'مجاني' : 'Free'}</span>
            </div>
            <div className="flex justify-between text-base font-bold text-gray-900 pt-2 border-t border-gray-100">
              <span>{t('cart.total')}</span>
              <span className="text-blue-600">{formatPrice(cart.totalPrice)}</span>
            </div>
          </div>
        </div>
      </div>
    </div>
  )
}
