import { useState, useEffect, type FormEvent } from 'react'
import { useParams, Link } from 'react-router-dom'
import { ShoppingBag, Star, Check, BadgeCheck } from 'lucide-react'
import { productService } from '../../services/productService'
import { wishlistService } from '../../services/wishlistService'
import { useCart } from '../../context/CartContext'
import type { Product } from '../../types'
import { useAuth } from '../../context/AuthContext'
import { useLanguage } from '../../context/LanguageContext'
import {
  reviewService,
  type ProductReview,
  type ProductReviewList,
  type ReviewEligibility,
} from '../../services/reviewService'
import { ProductCard } from '../../components/ProductCard'
import { ProductGallery } from '../../components/ProductGallery'
import toast from 'react-hot-toast'

export default function ProductDetailsPage() {
  const { id } = useParams<{ id: string }>()
  const { addToCart } = useCart()
  const { user } = useAuth()
  const { t, isRTL, formatPrice, formatCount, translateCategory } = useLanguage()

  const [product, setProduct] = useState<Product | null>(null)
  const [relatedProducts, setRelatedProducts] = useState<Product[]>([])
  const [isLoading, setIsLoading] = useState(true)
  const [notFound, setNotFound] = useState(false)
  const [count, setCount] = useState(1)
  const [added, setAdded] = useState(false)
  const [wished, setWished] = useState(false)
  const [reviews, setReviews] = useState<ProductReviewList | null>(null)
  const [reviewEligibility, setReviewEligibility] = useState<ReviewEligibility | null>(null)
  const [reviewRating, setReviewRating] = useState(5)
  const [reviewTitle, setReviewTitle] = useState('')
  const [reviewComment, setReviewComment] = useState('')
  const [reviewSubmitting, setReviewSubmitting] = useState(false)

  useEffect(() => {
    if (!id) return
    setIsLoading(true)
    setNotFound(false)
    setCount(1)
    productService
      .getById(Number(id))
      .then((item) => {
        setProduct(item)
        productService
          .getByCategory(item.categoryId, 1, 5)
          .then((res) => setRelatedProducts(res.items.filter((p) => p.id !== item.id).slice(0, 4)))
          .catch(() => setRelatedProducts([]))
      })
      .catch(() => setNotFound(true))
      .finally(() => setIsLoading(false))
  }, [id])

  useEffect(() => {
    if (!id) return
    const productId = Number(id)
    reviewService.getForProduct(productId).then(setReviews).catch(() => {})
    if (user) {
      reviewService
        .getEligibility(productId)
        .then(setReviewEligibility)
        .catch(() => setReviewEligibility(null))
    } else {
      setReviewEligibility(null)
    }
  }, [id, user])

  const submitReview = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (!product) return
    setReviewSubmitting(true)
    try {
      await reviewService.submit(product.id, reviewRating, reviewTitle, reviewComment)
      setReviewTitle('')
      setReviewComment('')
      setReviewEligibility(await reviewService.getEligibility(product.id))
      toast.success(isRTL ? 'تم إرسال تقييمك للمراجعة والاعتماد' : 'Review submitted for moderation.')
    } catch (error: any) {
      toast.error(
        error.response?.data?.message ??
          (isRTL ? 'تعذّر إرسال التقييم حالياً' : 'Could not submit your review.')
      )
    } finally {
      setReviewSubmitting(false)
    }
  }

  const handleAddToCart = async () => {
    if (!product || product.stockQuantity <= 0) return
    await addToCart(product.id, count)
    setAdded(true)
    setTimeout(() => setAdded(false), 2000)
  }

  const handleSaveWishlist = async () => {
    if (!product) return
    if (!user) {
      toast.error(isRTL ? 'سجّل دخولك لحفظ المنتجات في المفضّلة' : 'Sign in to save products')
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

  if (isLoading) {
    return (
      <div className="nx-container py-8">
        <div className="grid lg:grid-cols-[1.14fr_1fr] gap-10 lg:gap-14">
          <div className="aspect-[4/3] skeleton rounded-[16px]" />
          <div className="space-y-5 py-4">
            <div className="h-7 w-24 skeleton rounded-full" />
            <div className="h-11 w-3/4 skeleton rounded" />
            <div className="h-6 w-1/2 skeleton rounded" />
            <div className="h-9 w-1/3 skeleton rounded" />
            <div className="h-12 w-full skeleton rounded-[8px]" />
          </div>
        </div>
      </div>
    )
  }

  if (notFound || !product) {
    return (
      <div className="nx-container flex flex-col items-center justify-center py-28 gap-4 text-center">
        <ShoppingBag className="h-14 w-14 text-[#c8d2d9]" />
        <h2 className="text-2xl font-bold text-[#15202c]">{t('products.no_products')}</h2>
        <p className="text-[#52606b]">{t('products.no_products_sub')}</p>
        <Link to="/products" className="btn-primary">
          {t('cart.browse')}
        </Link>
      </div>
    )
  }

  // Split description cleanly into short subtitle (first sentence) + detailed about text
  const rawDesc = (product.description || '').trim()
  const dotIdx = rawDesc.indexOf('.')
  const shortSubtitle =
    dotIdx > 0 && dotIdx < 70
      ? rawDesc.slice(0, dotIdx).trim()
      : translateCategory(product.categoryName)
  const fullDescription =
    dotIdx > 0 && dotIdx < 70 && rawDesc.slice(dotIdx + 1).trim().length > 10
      ? rawDesc.slice(dotIdx + 1).trim()
      : rawDesc || t('product.no_description')

  const isOut = product.stockQuantity <= 0
  const isLow = product.stockQuantity > 0 && product.stockQuantity <= 5

  return (
    <div className="nx-container pt-6 pb-10">
      {/* ── Breadcrumb (Matching Figma 1:298: المتجر / صوتيات / تفاصيل المنتج) ── */}
      <nav
        className="flex flex-wrap items-center gap-2.5 text-[15px] text-[#52606b] mb-6"
        aria-label="Breadcrumb"
      >
        <Link to="/products" className="hover:text-[#15202c] transition-colors">
          {t('product.store')}
        </Link>
        <span>/</span>
        <Link
          to={`/products?categoryId=${product.categoryId}`}
          className="hover:text-[#15202c] transition-colors"
        >
          {translateCategory(product.categoryName)}
        </Link>
        <span>/</span>
        <span className="text-[#52606b]">{t('product.details_crumb')}</span>
      </nav>

      {/* ── Main Split Section (In RTL: 1st child = Right Photo, 2nd child = Left Info, matching Figma 572/media_0.png!) ── */}
      <div className="grid grid-cols-1 lg:grid-cols-[1.15fr_1fr] gap-8 lg:gap-14 items-start">
        {/* Product Photos gallery (Right column in RTL) */}
        <ProductGallery
          images={
            product.imageUrls && product.imageUrls.length > 0
              ? product.imageUrls
              : product.imageUrl
              ? [product.imageUrl]
              : []
          }
          alt={product.name}
        />

        {/* Product Details & Purchase Box (Left column in RTL) */}
        <div className="flex flex-col pt-1 lg:pt-3">
          {/* Status Pill Badge (`• متوفّر`) */}
          <div className="flex items-center justify-between gap-3">
            <span
              className={`inline-flex items-center gap-2 rounded-full px-3.5 py-1 text-[13px] font-bold ${
                isOut
                  ? 'bg-red-50 text-red-700'
                  : isLow
                  ? 'bg-[#fff1d5] text-[#92540b]'
                  : 'bg-[#e2f4e9] text-[#145f42]'
              }`}
            >
              <span
                className={`h-1.5 w-1.5 rounded-full ${
                  isOut ? 'bg-red-600' : isLow ? 'bg-[#92540b]' : 'bg-[#145f42]'
                }`}
              />
              {isOut ? t('product.out_of_stock') : isLow ? t('product.low_stock') : t('product.available')}
            </span>

            {reviews && reviews.totalCount > 0 && (
              <a
                href="#reviews-section"
                className="inline-flex items-center gap-1.5 text-sm font-bold text-[#15202c] hover:text-[#204bc2]"
              >
                <Star className="h-4 w-4 fill-amber-400 text-amber-400" />
                <span>{reviews.averageRating.toFixed(1)}</span>
                <span className="text-xs font-normal text-[#52606b]">
                  ({formatCount(reviews.totalCount)})
                </span>
              </a>
            )}
          </div>

          {/* Product Name */}
          <h1
            dir="auto"
            className="mt-3 font-latin text-[34px] sm:text-[42px] font-bold leading-[1.2] text-[#15202c]"
          >
            {product.name}
          </h1>

          {/* Subtitle */}
          <p className="mt-2.5 text-[18px] sm:text-[20px] leading-[28px] text-[#52606b]">
            {shortSubtitle}
          </p>

          {/* Price */}
          <div className="mt-5 pb-6 border-b border-[#d6dcd8]">
            <span className="text-[30px] sm:text-[34px] font-bold leading-[1.2] text-[#204bc2]">
              {formatPrice(product.price)}
            </span>
          </div>

          {/* Quantity Row (Matching Figma: الكمية on right, − 1 + box on left) */}
          <div className="mt-6 flex items-center justify-between gap-4">
            <span className="text-[16px] font-bold text-[#15202c]">{t('product.quantity')}</span>

            <div className="inline-flex h-[44px] items-center rounded-[8px] border border-[#d6dcd8] bg-white">
              <button
                type="button"
                onClick={() => setCount(Math.min(Math.max(1, product.stockQuantity), count + 1))}
                disabled={isOut || count >= product.stockQuantity}
                aria-label="Increase quantity"
                className="flex h-full w-[42px] items-center justify-center hover:bg-[#f8f9f6] disabled:opacity-40 disabled:cursor-not-allowed transition-colors"
              >
                <img src="/figma-icons/plus.svg" alt="" className="block" />
              </button>
              <span className="min-w-[44px] text-center text-[16px] font-bold text-[#15202c]">
                {formatCount(count)}
              </span>
              <button
                type="button"
                onClick={() => setCount(Math.max(1, count - 1))}
                disabled={count <= 1}
                aria-label="Decrease quantity"
                className="flex h-full w-[42px] items-center justify-center hover:bg-[#f8f9f6] disabled:opacity-40 disabled:cursor-not-allowed transition-colors"
              >
                <img src="/figma-icons/minus.svg" alt="" className="block" />
              </button>
            </div>
          </div>

          {/* Primary Add to Cart + Square Wishlist Button Row (Matching Figma 572/media_0.png) */}
          <div className="mt-5 flex items-center gap-3">
            <button
              type="button"
              onClick={handleAddToCart}
              disabled={isOut}
              className={`relative flex-1 inline-flex h-[50px] items-center justify-between rounded-[8px] px-5 text-[17px] font-bold text-white transition-all duration-200 ${
                added
                  ? 'bg-[#176240]'
                  : 'bg-[#122130] hover:bg-[#1b3147] active:scale-[0.99] disabled:opacity-50 disabled:cursor-not-allowed'
              }`}
            >
              <span className="flex-1 text-center inline-flex items-center justify-center gap-2">
                {added ? (
                  <>
                    <Check className="h-5 w-5" />
                    <span>{t('product.added')}</span>
                  </>
                ) : (
                  <span>
                    {t('product.add_to_cart')}
                    {count > 1 ? ` · ${formatPrice(product.price * count)}` : ''}
                  </span>
                )}
              </span>
              {!added && (
                <img
                  src="/figma-icons/arrow-left-light.svg"
                  alt=""
                  className={`block shrink-0 ${isRTL ? '' : 'rotate-180'}`}
                />
              )}
            </button>

            <button
              type="button"
              onClick={handleSaveWishlist}
              aria-label={t('nav.wishlist')}
              className={`inline-flex h-[50px] w-[50px] shrink-0 items-center justify-center rounded-[8px] border bg-white transition-all hover:bg-[#eaf0eb] ${
                wished ? 'border-rose-300 bg-rose-50' : 'border-[#d6dcd8]'
              }`}
            >
              <img src="/figma-icons/heart-square.svg" alt="" className="block" />
            </button>
          </div>
        </div>
      </div>

      {/* ── About Product Section (Matching Figma: عن المنتج) ── */}
      <section className="mt-14 border-t border-[#d6dcd8] pt-9">
        <h2 className="text-[24px] sm:text-[26px] font-bold text-[#15202c]">{t('product.about')}</h2>
        <p className="mt-3 max-w-4xl text-[16px] sm:text-[17px] leading-[1.8] text-[#52606b]">
          {fullDescription}
        </p>
      </section>

      {/* ── Customer Reviews Section (Matching Figma: تقييمات المشترين) ── */}
      <section id="reviews-section" className="mt-10 border-t border-[#d6dcd8] pt-9">
        <div className="mb-6 flex flex-wrap items-baseline justify-between gap-4">
          <div>
            <h2 className="text-[24px] sm:text-[26px] font-bold text-[#15202c]">
              {t('product.reviews')}
            </h2>
            {reviews && reviews.totalCount > 0 && (
              <p className="mt-1 text-sm text-[#52606b]">{t('product.reviews_note')}</p>
            )}
          </div>

          {reviews && reviews.totalCount > 0 && (
            <div className="inline-flex items-center gap-2 rounded-full border border-[#d6dcd8] bg-white px-4 py-1.5">
              <Star className="h-4 w-4 fill-amber-400 text-amber-400" />
              <span className="font-bold text-[#15202c]">{reviews.averageRating.toFixed(1)} / 5</span>
              <span className="text-xs text-[#52606b]">
                ({formatCount(reviews.totalCount)} {t('product.published_reviews')})
              </span>
            </div>
          )}
        </div>

        {/* Review Submission Form for Verified Buyers */}
        {user && reviewEligibility?.canReview && (
          <form
            onSubmit={submitReview}
            className="mb-8 rounded-[12px] border border-[#d6dcd8] bg-white p-6"
          >
            <h3 className="mb-4 text-lg font-bold text-[#15202c]">{t('product.write_review')}</h3>
            <label className="mb-4 block text-sm font-semibold text-[#15202c]">
              {t('product.rating_label')}
              <span className="mt-2 flex gap-1">
                {[1, 2, 3, 4, 5].map((rating) => (
                  <button
                    type="button"
                    key={rating}
                    aria-label={`${rating} stars`}
                    onClick={() => setReviewRating(rating)}
                    className="p-0.5"
                  >
                    <Star
                      className={`h-6 w-6 ${
                        rating <= reviewRating
                          ? 'fill-amber-400 text-amber-400'
                          : 'text-[#d6dcd8]'
                      }`}
                    />
                  </button>
                ))}
              </span>
            </label>
            <input
              value={reviewTitle}
              onChange={(event) => setReviewTitle(event.target.value)}
              maxLength={120}
              placeholder={t('product.review_title_ph')}
              className="input mb-3 text-sm"
            />
            <textarea
              value={reviewComment}
              onChange={(event) => setReviewComment(event.target.value)}
              required
              minLength={5}
              maxLength={1500}
              rows={3}
              placeholder={t('product.review_comment_ph')}
              className="input mb-3 text-sm"
            />
            <button disabled={reviewSubmitting} className="btn-primary py-2.5 px-5 text-sm">
              {reviewSubmitting ? t('product.submitting_review') : t('product.submit_review')}
            </button>
          </form>
        )}

        {user && reviewEligibility && !reviewEligibility.canReview && reviewEligibility.myReviewStatus && (
          <div className="mb-6 rounded-[10px] border border-[#d6dcd8] bg-white px-4 py-3 text-sm text-[#52606b]">
            {reviewEligibility.myReviewStatus === 'Pending'
              ? t('product.review_pending')
              : reviewEligibility.myReviewStatus === 'Approved'
              ? t('product.review_approved')
              : reviewEligibility.myReviewStatus === 'Rejected'
              ? t('product.review_rejected')
              : t('product.review_must_buy')}
          </div>
        )}

        {/* Reviews List */}
        {!reviews || reviews.totalCount === 0 ? (
          <p className="text-[16px] text-[#52606b]">{t('product.no_reviews')}</p>
        ) : (
          <div className="grid gap-4 md:grid-cols-2">
            {reviews.items.map((review: ProductReview) => (
              <article
                key={review.id}
                className="rounded-[12px] border border-[#d6dcd8] bg-white p-5"
              >
                <div className="flex flex-wrap items-start justify-between gap-3">
                  <div>
                    <div className="mb-1.5 flex gap-0.5">
                      {[1, 2, 3, 4, 5].map((rating) => (
                        <Star
                          key={rating}
                          className={`h-4 w-4 ${
                            rating <= review.rating
                              ? 'fill-amber-400 text-amber-400'
                              : 'text-[#d6dcd8]'
                          }`}
                        />
                      ))}
                    </div>
                    <h3 className="font-bold text-[#15202c]">
                      {review.title || `${review.rating} ★`}
                    </h3>
                  </div>
                  <span className="inline-flex items-center gap-1 rounded-full bg-[#e2f4e9] px-2.5 py-1 text-xs font-bold text-[#145f42]">
                    <BadgeCheck className="h-3.5 w-3.5" />
                    {t('product.verified_purchase')}
                  </span>
                </div>
                <p className="mt-2.5 text-[15px] leading-relaxed text-[#52606b]">
                  {review.comment}
                </p>
                <p className="mt-3 text-xs font-medium text-[#52606b]/80">
                  {review.customerName} ·{' '}
                  {new Date(review.createdAt).toLocaleDateString(isRTL ? 'ar-EG' : 'en-US')}
                </p>
              </article>
            ))}
          </div>
        )}
      </section>

      {/* ── Related Products ── */}
      {relatedProducts.length > 0 && (
        <section className="mt-14 border-t border-[#d6dcd8] pt-9">
          <div className="mb-6 flex items-baseline justify-between gap-4">
            <h2 className="text-[24px] font-bold text-[#15202c]">{t('product.related')}</h2>
            <Link
              to={`/products?categoryId=${product.categoryId}`}
              className="text-sm font-bold text-[#204bc2] hover:underline"
            >
              {t('home.all_products_link')}
            </Link>
          </div>
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-5">
            {relatedProducts.map((item) => (
              <ProductCard key={item.id} product={item} />
            ))}
          </div>
        </section>
      )}
    </div>
  )
}
