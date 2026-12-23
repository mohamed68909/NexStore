import { useState, useEffect } from 'react'
import { useParams, Link, useNavigate } from 'react-router-dom'
import { Package, ArrowLeft, ArrowRight } from 'lucide-react'
import { orderService } from '../../services/orderService'
import { useLanguage } from '../../context/LanguageContext'
import type { OrderFull } from '../../types'

export default function OrderDetailPage() {
  const { id } = useParams<{ id: string }>()
  const navigate = useNavigate()
  const { isRTL, formatPrice, formatCount } = useLanguage()
  const [order, setOrder] = useState<OrderFull | null>(null)
  const [isLoading, setIsLoading] = useState(true)
  const [error, setError] = useState(false)

  useEffect(() => {
    if (!id) return
    orderService
      .getById(Number(id))
      .then(setOrder)
      .catch(() => setError(true))
      .finally(() => setIsLoading(false))
  }, [id])

  const BackIcon = isRTL ? ArrowRight : ArrowLeft

  if (isLoading) {
    return (
      <div className="nx-container max-w-3xl py-8 space-y-4">
        <div className="h-8 skeleton rounded w-1/3" />
        <div className="card p-6 space-y-4">
          {Array.from({ length: 4 }).map((_, i) => (
            <div key={i} className="h-4 skeleton rounded" />
          ))}
        </div>
      </div>
    )
  }

  if (error || !order) {
    return (
      <div className="nx-container flex flex-col items-center justify-center py-28 gap-4 text-center">
        <Package className="h-14 w-14 text-[#c8d2d9]" />
        <h2 className="text-2xl font-bold text-[#15202c]">
          {isRTL ? 'لم يتم العثور على الطلب' : 'Order not found'}
        </h2>
        <Link to="/orders" className="btn-primary">
          {isRTL ? 'العودة إلى طلباتي' : 'Back to Orders'}
        </Link>
      </div>
    )
  }

  return (
    <div className="nx-container max-w-3xl py-8">
      <button onClick={() => navigate('/orders')} className="btn-ghost mb-5">
        <BackIcon className="w-4 h-4" />
        <span>{isRTL ? 'العودة إلى طلباتي' : 'Back to Orders'}</span>
      </button>

      <h1 className="text-3xl font-bold text-[#15202c] mb-6">
        {isRTL ? `تفاصيل الطلب #${order.header.id}` : `Order #${order.header.id}`}
      </h1>

      {/* Order Info */}
      <div className="card p-6 mb-5">
        <h2 className="font-bold text-[#15202c] mb-4 flex items-center gap-2">
          <Package className="w-5 h-5 text-[#204bc2]" />
          {isRTL ? 'بيانات الطلب والشحن' : 'Order Information'}
        </h2>
        <div className="grid grid-cols-2 gap-4 text-sm">
          <div>
            <p className="text-[#52606b]">{isRTL ? 'حالة الطلب' : 'Status'}</p>
            <p className="font-bold text-[#15202c] mt-0.5">{order.header.orderStatus}</p>
          </div>
          <div>
            <p className="text-[#52606b]">{isRTL ? 'حالة الدفع' : 'Payment'}</p>
            <p className="font-bold text-[#15202c] mt-0.5">{order.header.paymentStatus}</p>
          </div>
          <div>
            <p className="text-[#52606b]">{isRTL ? 'تاريخ الطلب' : 'Date'}</p>
            <p className="font-bold text-[#15202c] mt-0.5">
              {new Date(order.header.orderDate).toLocaleDateString(isRTL ? 'ar-EG' : 'en-US', {
                year: 'numeric',
                month: 'long',
                day: 'numeric',
              })}
            </p>
          </div>
          <div>
            <p className="text-[#52606b]">{isRTL ? 'الإجمالي' : 'Total'}</p>
            <p className="font-bold text-[#204bc2] text-base mt-0.5">
              {formatPrice(order.header.totalPrice)}
            </p>
          </div>
          <div>
            <p className="text-[#52606b]">{isRTL ? 'الاسم' : 'Name'}</p>
            <p className="font-bold text-[#15202c] mt-0.5">{order.header.name}</p>
          </div>
          <div>
            <p className="text-[#52606b]">{isRTL ? 'المدينة' : 'City'}</p>
            <p className="font-bold text-[#15202c] mt-0.5">{order.header.city}</p>
          </div>
        </div>
      </div>

      {/* Items */}
      <div className="card p-6">
        <h2 className="font-bold text-[#15202c] mb-4">
          {isRTL
            ? `المنتجات (${formatCount(order.details.length)})`
            : `Items (${order.details.length})`}
        </h2>
        <div className="divide-y divide-[#eaf0eb]">
          {order.details.map((d, i) => (
            <div key={i} className="flex items-center justify-between py-3.5 gap-4">
              <div>
                <p className="font-latin font-bold text-[#15202c] text-[15px]">{d.productName}</p>
                <p className="text-xs text-[#52606b] mt-0.5">
                  {isRTL ? 'الكمية:' : 'Qty:'} {formatCount(d.count)} × {formatPrice(d.price)}
                </p>
              </div>
              <span className="font-bold text-[#15202c] text-[15px] shrink-0">
                {formatPrice(d.price * d.count)}
              </span>
            </div>
          ))}
        </div>
        <div className="flex justify-between items-center pt-4 border-t border-[#d6dcd8] mt-2">
          <span className="font-bold text-[18px] text-[#15202c]">
            {isRTL ? 'الإجمالي' : 'Total'}
          </span>
          <span className="font-bold text-[#204bc2] text-[20px]">
            {formatPrice(order.header.totalPrice)}
          </span>
        </div>
      </div>
    </div>
  )
}
