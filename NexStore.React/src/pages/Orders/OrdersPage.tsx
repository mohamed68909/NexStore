import { useState, useEffect } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { Package, ChevronRight, ChevronLeft, CheckCircle2, Clock, XCircle } from 'lucide-react'
import { orderService } from '../../services/orderService'
import { cartService } from '../../services/cartService'
import { useLanguage } from '../../context/LanguageContext'
import type { OrderHeader } from '../../types'
import toast from 'react-hot-toast'

const statusConfig: Record<
  string,
  { labelAr: string; labelEn: string; color: string; icon: typeof CheckCircle2 }
> = {
  Pending: {
    labelAr: 'بانتظار الدفع',
    labelEn: 'Pending',
    color: 'text-[#835008] bg-[#fff2d8]',
    icon: Clock,
  },
  Approved: {
    labelAr: 'مؤكد',
    labelEn: 'Confirmed',
    color: 'text-[#145f42] bg-[#e2f4e9]',
    icon: CheckCircle2,
  },
  Processing: {
    labelAr: 'قيد التجهيز',
    labelEn: 'Processing',
    color: 'text-[#2648a6] bg-[#e8efff]',
    icon: Clock,
  },
  Shipped: {
    labelAr: 'تم الشحن',
    labelEn: 'Shipped',
    color: 'text-[#145f42] bg-[#e2f4e9]',
    icon: Package,
  },
  Cancelled: {
    labelAr: 'ملغي',
    labelEn: 'Cancelled',
    color: 'text-red-700 bg-red-50',
    icon: XCircle,
  },
  Refund: {
    labelAr: 'مسترد',
    labelEn: 'Refunded',
    color: 'text-[#52606b] bg-[#eaf0eb]',
    icon: XCircle,
  },
}

export default function OrdersPage() {
  const { isRTL, formatPrice } = useLanguage()
  const [orders, setOrders] = useState<OrderHeader[]>([])
  const [isLoading, setIsLoading] = useState(true)
  const [searchParams, setSearchParams] = useSearchParams()

  useEffect(() => {
    const loadOrders = async () => {
      try {
        if (searchParams.get('payment') === 'success') {
          const orderId = Number(searchParams.get('id'))
          if (Number.isInteger(orderId) && orderId > 0) await cartService.confirmCheckout(orderId)
          toast.success(
            isRTL ? 'تم الدفع وتأكيد طلبك بنجاح!' : 'Payment successful! Your order has been placed.',
            { duration: 5000 }
          )
          setSearchParams({}, { replace: true })
        }
        setOrders(await orderService.getAll())
      } catch {
        toast.error(
          isRTL ? 'تعذّر تحميل الطلبات حالياً، أعد المحاولة.' : 'Could not load orders right now.'
        )
        try {
          setOrders(await orderService.getAll())
        } catch {
          /* handled above */
        }
      } finally {
        setIsLoading(false)
      }
    }
    void loadOrders()
  }, [searchParams, setSearchParams, isRTL])

  const ArrowIcon = isRTL ? ChevronLeft : ChevronRight

  if (isLoading) {
    return (
      <div className="nx-container max-w-4xl py-8 space-y-4">
        {Array.from({ length: 3 }).map((_, i) => (
          <div key={i} className="card p-6 space-y-3">
            <div className="h-5 skeleton rounded w-1/4" />
            <div className="h-4 skeleton rounded w-1/2" />
            <div className="h-4 skeleton rounded w-1/3" />
          </div>
        ))}
      </div>
    )
  }

  return (
    <div className="nx-container max-w-4xl py-8">
      <h1 className="text-[34px] sm:text-[42px] font-bold text-[#15202c] mb-7">
        {isRTL ? 'طلباتي' : 'My Orders'}
      </h1>

      {orders.length === 0 ? (
        <div className="flex flex-col items-center justify-center py-20 gap-4 text-center card">
          <Package className="w-14 h-14 text-[#c8d2d9]" />
          <h3 className="text-xl font-bold text-[#15202c]">
            {isRTL ? 'لا توجد طلبات حتى الآن' : 'No orders yet'}
          </h3>
          <p className="text-[#52606b]">
            {isRTL ? 'ابدأ التسوق لتظهر طلباتك هنا' : 'Start shopping to see your orders here'}
          </p>
          <Link to="/products" className="btn-primary">
            {isRTL ? 'تصفّح المتجر' : 'Explore Store'}
          </Link>
        </div>
      ) : (
        <div className="space-y-3.5">
          {orders.map((order) => {
            const status = statusConfig[order.orderStatus] ?? statusConfig['Pending']
            const StatusIcon = status.icon
            return (
              <Link
                key={order.id}
                to={`/orders/${order.id}`}
                className="card p-5 sm:p-6 flex items-center justify-between gap-4 hover:border-[#b5c0ba] hover:shadow-sm transition-all duration-200 group"
              >
                <div className="flex items-start gap-4">
                  <div className="w-12 h-12 bg-[#f8f9f6] border border-[#eaf0eb] rounded-[10px] flex items-center justify-center shrink-0">
                    <Package className="w-5 h-5 text-[#204bc2]" />
                  </div>
                  <div>
                    <div className="flex flex-wrap items-center gap-2.5 mb-1">
                      <span className="font-latin font-bold text-[17px] text-[#15202c]">
                        #{order.id}
                      </span>
                      <span
                        className={`inline-flex items-center gap-1.5 text-xs font-bold px-2.5 py-1 rounded-full ${status.color}`}
                      >
                        <StatusIcon className="w-3.5 h-3.5" />
                        {isRTL ? status.labelAr : status.labelEn}
                      </span>
                    </div>
                    <p className="text-sm text-[#52606b]">
                      {new Date(order.orderDate).toLocaleDateString(isRTL ? 'ar-EG' : 'en-US', {
                        year: 'numeric',
                        month: 'long',
                        day: 'numeric',
                      })}
                    </p>
                    <p className="text-sm text-[#52606b] mt-0.5">
                      {order.name} · {order.city}
                    </p>
                  </div>
                </div>
                <div className="flex items-center gap-3 shrink-0">
                  <span className="text-[18px] font-bold text-[#204bc2]">
                    {formatPrice(order.totalPrice)}
                  </span>
                  <ArrowIcon className="w-5 h-5 text-[#c8d2d9] group-hover:text-[#15202c] transition-colors" />
                </div>
              </Link>
            )
          })}
        </div>
      )}
    </div>
  )
}
