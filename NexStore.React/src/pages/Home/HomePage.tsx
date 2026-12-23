import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { Sparkles, Tag } from 'lucide-react'
import { productService } from '../../services/productService'
import { categoryService } from '../../services/categoryService'
import { ProductCard, ProductCardSkeleton } from '../../components/ProductCard'
import { useLanguage } from '../../context/LanguageContext'
import type { Product, Category } from '../../types'

const previewProducts: Product[] = [
  {
    id: -1,
    name: 'QuietTone Wireless',
    description: 'سماعات رأس لاسلكية',
    price: 6499,
    stockQuantity: 40,
    imageUrl: '/Images/Products/product_11.jpg',
    categoryId: 0,
    categoryName: 'صوتيات',
  },
  {
    id: -2,
    name: 'StudioBook 14 OLED',
    description: 'لابتوب نحيف بشاشة OLED',
    price: 48900,
    stockQuantity: 25,
    imageUrl: '/Images/Products/product_04.jpg',
    categoryId: 0,
    categoryName: 'حواسيب',
  },
  {
    id: -3,
    name: 'Galaxy S21 5G',
    description: 'هاتف ذكي سريع بشبكة 5G',
    price: 24999,
    stockQuantity: 27,
    imageUrl: '/Images/Products/product_07.jpg',
    categoryId: 0,
    categoryName: 'هواتف',
  },
  {
    id: -4,
    name: 'Pro Camera Phone',
    description: 'هاتف بكاميرا احترافية',
    price: 46500,
    stockQuantity: 30,
    imageUrl: '/Images/Products/product_06.jpg',
    categoryId: 0,
    categoryName: 'هواتف',
  },
]

interface HeroSlide {
  productName: string
  image: string
  title1Ar: string
  title2Ar: string
  leadAr: string
  ctaAr: string
  title1En: string
  title2En: string
  leadEn: string
  ctaEn: string
}

const heroSlides: HeroSlide[] = [
  {
    productName: 'QuietTone Wireless',
    image: '/Images/Products/product_11.jpg',
    title1Ar: 'اسمع يومك',
    title2Ar: 'بطريقتك.',
    leadAr: 'سماعات لاسلكية للعمل والموسيقى، أينما كنت.',
    ctaAr: 'اكتشف السماعة',
    title1En: 'Hear your day',
    title2En: 'your way.',
    leadEn: 'Wireless headphones for work and music, wherever you go.',
    ctaEn: 'Discover headphones',
  },
  {
    productName: 'StudioBook 14 OLED',
    image: '/Images/Products/product_04.jpg',
    title1Ar: 'مساحة أوسع',
    title2Ar: 'لأفكارك.',
    leadAr: 'لابتوب نحيف بشاشة OLED نابضة بالألوان للعمل والإبداع طوال اليوم.',
    ctaAr: 'اكتشف اللابتوب',
    title1En: 'Make room',
    title2En: 'for ideas.',
    leadEn: 'Ultra-slim OLED laptop built for creators and everyday productivity.',
    ctaEn: 'Discover laptop',
  },
  {
    productName: 'Pro Camera Phone',
    image: '/Images/Products/product_06.jpg',
    title1Ar: 'وثّق اللحظة',
    title2Ar: 'بأدق تفصيل.',
    leadAr: 'نظام كاميرات احترافي ثلاثي وتصوير ليلي مذهل بدقة سينمائية 4K.',
    ctaAr: 'اكتشف الهاتف',
    title1En: 'Capture life',
    title2En: 'in focus.',
    leadEn: 'Pro triple-camera phone engineered for low-light and 4K cinema.',
    ctaEn: 'Discover phone',
  },
]

const figmaCategories = [
  { key: 'صوتيات', labelEn: 'Audio', icon: '/figma-icons/cat-audio.svg', fallbackQuery: 'صوتيات' },
  { key: 'حواسيب', labelEn: 'Computers', icon: '/figma-icons/cat-laptop.svg', fallbackQuery: 'حواسيب' },
  { key: 'هواتف', labelEn: 'Phones', icon: '/figma-icons/cat-phone.svg', fallbackQuery: 'هواتف' },
  { key: 'ساعات ذكية', labelEn: 'Smart Watches', icon: '/figma-icons/cat-watch.svg', fallbackQuery: 'ساعات' },
]

export default function HomePage() {
  const { t, isRTL } = useLanguage()
  const [products, setProducts] = useState<Product[]>([])
  const [categories, setCategories] = useState<Category[]>([])
  const [isLoading, setIsLoading] = useState(true)
  const [showingPreview, setShowingPreview] = useState(false)
  const [activeSlide, setActiveSlide] = useState(0)

  useEffect(() => {
    let isCurrent = true

    Promise.allSettled([productService.getAll(1, 12), categoryService.getAll()]).then(
      ([productsResult, categoriesResult]) => {
        if (!isCurrent) return

        if (productsResult.status === 'fulfilled' && productsResult.value.items.length > 0) {
          setProducts(productsResult.value.items)
          setShowingPreview(false)
        } else {
          setProducts(previewProducts)
          setShowingPreview(true)
        }

        if (categoriesResult.status === 'fulfilled' && categoriesResult.value.length > 0) {
          setCategories(categoriesResult.value)
        }

        setIsLoading(false)
      }
    )

    return () => {
      isCurrent = false
    }
  }, [])

  const slide = heroSlides[activeSlide]
  const matchedSlideProduct = products.find(
    (p) => p.name.toLowerCase() === slide.productName.toLowerCase()
  )
  const heroHref =
    matchedSlideProduct && matchedSlideProduct.id > 0
      ? `/products/${matchedSlideProduct.id}`
      : `/products?q=${encodeURIComponent(slide.productName)}`

  // Map the 4 Figma category cards directly to seeded DB category IDs
  const categoryCards = figmaCategories.map((fc) => {
    const found = categories.find(
      (c) =>
        c.name === fc.key ||
        c.name.toLowerCase().includes(fc.labelEn.split(' ')[0].toLowerCase())
    )
    return {
      label: isRTL ? fc.key : fc.labelEn,
      icon: fc.icon,
      href: found ? `/products?categoryId=${found.id}` : `/products?q=${encodeURIComponent(fc.fallbackQuery)}`,
    }
  })

  const topPicks = products.slice(0, 4)
  const moreArrivals = products.slice(4, 8)

  return (
    <div className="pt-6 sm:pt-7 space-y-12 sm:space-y-14">
      {/* ── Hero Spotlight Banner (Matching Figma 1:136 Desktop & 1:930 Mobile) ── */}
      <section className="nx-container" aria-labelledby="hero-heading">
        <div className="overflow-hidden rounded-[18px] bg-[#122130] text-white shadow-[0_20px_45px_-22px_rgba(18,33,48,0.45)]">
          <div className="grid grid-cols-1 lg:grid-cols-2 lg:min-h-[436px]">
            {/* Copy Column (First in DOM => Right side in RTL Desktop, Bottom on Mobile via order) */}
            <div className="order-2 lg:order-1 flex flex-col justify-between px-6 py-8 sm:px-11 sm:py-11 lg:px-14 lg:py-11">
              <div>
                <div className="flex items-center justify-between gap-4">
                  <p className="font-latin text-[14px] font-bold leading-[18px] text-[#daed87]">
                    {slide.productName}
                  </p>

                  {/* Interactive Spotlight Switcher */}
                  <div className="flex items-center gap-1.5" role="tablist" aria-label="Featured products">
                    {heroSlides.map((s, idx) => (
                      <button
                        key={s.productName}
                        type="button"
                        onClick={() => setActiveSlide(idx)}
                        aria-label={s.productName}
                        aria-selected={idx === activeSlide}
                        className={`h-2 rounded-full transition-all duration-300 ${
                          idx === activeSlide
                            ? 'w-6 bg-[#daed87]'
                            : 'w-2 bg-white/25 hover:bg-white/50'
                        }`}
                      />
                    ))}
                  </div>
                </div>

                <h1
                  id="hero-heading"
                  className="mt-4 text-[40px] leading-[1.18] sm:text-[56px] lg:text-[66px] lg:leading-[1.22] font-bold tracking-tight text-white"
                >
                  <span className="block">{isRTL ? slide.title1Ar : slide.title1En}</span>
                  <span className="block text-[#daed87]">
                    {isRTL ? slide.title2Ar : slide.title2En}
                  </span>
                </h1>

                <p className="mt-4 max-w-[520px] text-[17px] sm:text-[20px] lg:text-[22px] leading-[1.5] text-[#c8d2d9]">
                  {isRTL ? slide.leadAr : slide.leadEn}
                </p>
              </div>

              <div className="mt-7 flex flex-wrap items-center gap-4">
                <Link
                  to={heroHref}
                  className="inline-flex h-[54px] sm:h-[56px] min-w-[205px] items-center justify-between gap-4 rounded-[8px] bg-[#daed87] px-6 text-[17px] font-bold text-[#15202c] transition-all duration-200 hover:bg-[#e5f59d] hover:-translate-y-0.5 shadow-sm"
                >
                  <span className="flex-1 text-center">{isRTL ? slide.ctaAr : slide.ctaEn}</span>
                  <img
                    src="/figma-icons/arrow-left-dark.svg"
                    alt=""
                    className={`block shrink-0 ${isRTL ? '' : 'rotate-180'}`}
                  />
                </Link>
              </div>
            </div>

            {/* Product Visual Column (Left side in RTL Desktop, Top on Mobile matching Figma 1:930) */}
            <div className="order-1 lg:order-2 relative h-[250px] sm:h-[340px] lg:h-auto overflow-hidden bg-[#1b2d3e]">
              <img
                key={slide.image}
                src={slide.image}
                alt={slide.productName}
                className="h-full w-full object-cover transition-transform duration-700 hover:scale-[1.03]"
              />
            </div>
          </div>
        </div>
      </section>

      {/* ── Shop By Category (Matching Figma 1:146–1:167) ── */}
      <section className="nx-container" aria-labelledby="categories-heading">
        <h2
          id="categories-heading"
          className="text-[26px] sm:text-[31px] font-bold leading-[44px] text-[#15202c] mb-5"
        >
          {t('home.shop_by_cat')}
        </h2>

        <div className="grid grid-cols-2 lg:grid-cols-4 gap-3.5 sm:gap-5">
          {categoryCards.map((cat) => (
            <Link
              key={cat.label}
              to={cat.href}
              className="group flex h-[68px] sm:h-[72px] items-center gap-3.5 rounded-[12px] border border-[#d6dcd8] bg-white px-5 sm:px-6 transition-all duration-200 hover:-translate-y-0.5 hover:border-[#204bc2] hover:shadow-[0_10px_24px_-14px_rgba(32,75,194,0.3)]"
            >
              <img
                src={cat.icon}
                alt=""
                className="block shrink-0 transition-transform duration-200 group-hover:scale-110"
              />
              <span className="text-[18px] sm:text-[20px] font-bold leading-[28px] text-[#15202c] group-hover:text-[#204bc2] transition-colors">
                {cat.label}
              </span>
            </Link>
          ))}
        </div>
      </section>

      {/* ── Store Picks (Matching Figma 1:168–1:206) ── */}
      <section className="nx-container" aria-labelledby="picks-heading">
        <div className="mb-6 flex items-baseline justify-between gap-4">
          <h2
            id="picks-heading"
            className="text-[28px] sm:text-[36px] font-bold leading-[1.35] text-[#15202c]"
          >
            {t('home.store_picks')}
          </h2>
          <Link
            to="/products"
            className="text-[16px] sm:text-[17px] font-bold text-[#204bc2] hover:underline shrink-0"
          >
            {t('home.all_products_link')}
          </Link>
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-5">
          {isLoading
            ? Array.from({ length: 4 }).map((_, i) => <ProductCardSkeleton key={i} />)
            : topPicks.map((product) => (
                <ProductCard key={product.id} product={product} isPreview={showingPreview} />
              ))}
        </div>
      </section>

      {/* ── Subtle Coupon & Free Shipping Banner + More New Arrivals ── */}
      {!isLoading && moreArrivals.length > 0 && (
        <>
          <section className="nx-container">
            <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 rounded-[14px] border border-[#d6dcd8] bg-white px-6 py-4 shadow-xs">
              <div className="flex items-center gap-3.5">
                <span className="inline-flex h-10 w-10 shrink-0 items-center justify-center rounded-[10px] bg-[#daed87] text-[#15202c]">
                  <Tag className="h-5 w-5" />
                </span>
                <div>
                  <span className="inline-flex items-center gap-1 text-xs font-bold text-[#204bc2]">
                    <Sparkles className="h-3.5 w-3.5" /> {t('home.promo_badge')}
                  </span>
                  <p className="text-sm sm:text-[15px] font-semibold text-[#15202c]">
                    {t('home.promo_text')}
                  </p>
                </div>
              </div>
              <Link to="/products" className="btn-primary py-2.5 px-5 text-sm shrink-0">
                {t('home.promo_cta')}
              </Link>
            </div>
          </section>

          <section className="nx-container" aria-labelledby="arrivals-heading">
            <div className="mb-6 flex items-baseline justify-between gap-4">
              <h2
                id="arrivals-heading"
                className="text-[24px] sm:text-[28px] font-bold leading-[1.35] text-[#15202c]"
              >
                {t('home.more_arrivals')}
              </h2>
              <Link
                to="/products"
                className="text-[15px] font-bold text-[#204bc2] hover:underline shrink-0"
              >
                {t('home.all_products_link')}
              </Link>
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-5">
              {moreArrivals.map((product) => (
                <ProductCard key={product.id} product={product} />
              ))}
            </div>
          </section>
        </>
      )}
    </div>
  )
}
