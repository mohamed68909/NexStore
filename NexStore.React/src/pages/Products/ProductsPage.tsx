import { useState, useEffect, useCallback } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { X, ChevronLeft, ChevronRight, SearchX } from 'lucide-react'
import { productService } from '../../services/productService'
import { categoryService } from '../../services/categoryService'
import { ProductCard, ProductCardSkeleton } from '../../components/ProductCard'
import { useLanguage } from '../../context/LanguageContext'
import type { Category, PagedProducts } from '../../types'

// Keep Figma's 4 primary categories first, followed by remaining categories
const categoryOrder = ['صوتيات', 'حواسيب', 'هواتف', 'ساعات ذكية', 'أجهزة لوحية', 'ألعاب', 'إكسسوارات']

export default function ProductsPage() {
  const { t, isRTL, formatCount, translateCategory } = useLanguage()
  const [searchParams, setSearchParams] = useSearchParams()
  const [data, setData] = useState<PagedProducts | null>(null)
  const [categories, setCategories] = useState<Category[]>([])
  const [isLoading, setIsLoading] = useState(true)

  const q = searchParams.get('q') || ''
  const categoryId = searchParams.get('categoryId') ? Number(searchParams.get('categoryId')) : undefined
  const sort = searchParams.get('sort') || ''
  const page = Number(searchParams.get('page') || 1)

  const sortOptions = [
    { value: '', label: t('products.sort_latest') },
    { value: 'price_asc', label: t('products.sort_price_asc') },
    { value: 'price_desc', label: t('products.sort_price_desc') },
    { value: 'name_asc', label: t('products.sort_name_asc') },
  ]

  const loadProducts = useCallback(async () => {
    setIsLoading(true)
    try {
      const sortBy = sort.includes('price') ? 'price' : sort.includes('name') ? 'name' : undefined
      const sortDesc = sort.includes('desc')

      let result: PagedProducts
      if (q) {
        result = await productService.search(q, page, 12, categoryId)
      } else if (categoryId !== undefined) {
        result = await productService.getByCategory(categoryId, page, 12)
        // Client-side sort within category page if sort option selected
        if (sortBy === 'price') {
          result.items = [...result.items].sort((a, b) =>
            sortDesc ? b.price - a.price : a.price - b.price
          )
        } else if (sortBy === 'name') {
          result.items = [...result.items].sort((a, b) => a.name.localeCompare(b.name))
        }
      } else {
        result = await productService.getAll(page, 12, sortBy, sortDesc)
      }
      setData(result)
    } finally {
      setIsLoading(false)
    }
  }, [q, categoryId, sort, page])

  useEffect(() => {
    loadProducts()
  }, [loadProducts])

  useEffect(() => {
    categoryService
      .getAll()
      .then((list) => {
        const sorted = [...list].sort((a, b) => {
          const ia = categoryOrder.indexOf(a.name)
          const ib = categoryOrder.indexOf(b.name)
          if (ia === -1 && ib === -1) return a.id - b.id
          if (ia === -1) return 1
          if (ib === -1) return -1
          return ia - ib
        })
        setCategories(sorted)
      })
      .catch(() => {})
  }, [])

  const setParam = (key: string, value: string | null) => {
    const next = new URLSearchParams(searchParams)
    if (value === null) next.delete(key)
    else next.set(key, value)
    if (key !== 'page') next.delete('page')
    setSearchParams(next)
  }

  const activeCategory = categories.find((c) => c.id === categoryId)
  const activeCategoryLabel = activeCategory ? translateCategory(activeCategory.name) : null

  const PrevIcon = isRTL ? ChevronRight : ChevronLeft
  const NextIcon = isRTL ? ChevronLeft : ChevronRight

  return (
    <div className="nx-container pt-6 pb-8">
      {/* ── Breadcrumb (Figma 1:239) ── */}
      <nav className="flex items-center gap-2.5 text-[15px] text-[#52606b] mb-3" aria-label="Breadcrumb">
        <Link to="/" className="hover:text-[#15202c] transition-colors">
          {t('product.home')}
        </Link>
        <span>/</span>
        <span className="text-[#52606b]">{t('product.store')}</span>
        {activeCategoryLabel && (
          <>
            <span>/</span>
            <span className="font-semibold text-[#15202c]">{activeCategoryLabel}</span>
          </>
        )}
      </nav>

      {/* ── Page Heading (Figma 1:240 — Cairo Bold 49px) ── */}
      <h1 className="text-[36px] sm:text-[49px] font-bold leading-[1.35] text-[#15202c]">
        {q
          ? `${t('products.search_results')} "${q}"`
          : activeCategoryLabel ?? t('products.all')}
      </h1>

      {/* ── Horizontal Rounded Pill Category Bar (Figma 1:246–1:255) ── */}
      <div className="mt-6 flex flex-wrap items-center gap-2.5">
        <button
          type="button"
          onClick={() => setParam('categoryId', null)}
          className={`h-[42px] rounded-[21px] px-6 text-[16px] font-bold transition-all ${
            categoryId === undefined
              ? 'bg-[#122130] text-white shadow-xs'
              : 'bg-[#eaf0eb] text-[#15202c] hover:bg-[#dce6de]'
          }`}
        >
          {t('products.filter_all')}
        </button>

        {categories.map((cat) => {
          const isActive = categoryId === cat.id
          return (
            <button
              key={cat.id}
              type="button"
              onClick={() => setParam('categoryId', String(cat.id))}
              className={`h-[42px] rounded-[21px] px-6 text-[16px] font-bold transition-all ${
                isActive
                  ? 'bg-[#122130] text-white shadow-xs'
                  : 'bg-[#eaf0eb] text-[#15202c] hover:bg-[#dce6de]'
              }`}
            >
              {translateCategory(cat.name)}
            </button>
          )
        })}
      </div>

      {/* ── Count + Sort Row (Figma 1:256–1:257) ── */}
      <div className="mt-8 mb-5 flex flex-wrap items-center justify-between gap-3">
        <div className="flex items-center gap-3">
          {data && (
            <p className="text-[20px] font-bold leading-[28px] text-[#15202c]">
              {data.totalCount === 1
                ? t('products.found_one')
                : `${formatCount(data.totalCount)} ${t('products.found_unit')}`}
            </p>
          )}

          {q && (
            <button
              type="button"
              onClick={() => setParam('q', null)}
              className="inline-flex items-center gap-1.5 rounded-full border border-[#d6dcd8] bg-white px-3 py-1 text-xs font-bold text-[#15202c] hover:bg-[#eaf0eb]"
            >
              <span>"{q}"</span>
              <X className="h-3.5 w-3.5 text-[#52606b]" />
            </button>
          )}
        </div>

        <div className="flex items-center">
          <select
            value={sort}
            onChange={(e) => setParam('sort', e.target.value || null)}
            aria-label={t('products.sort_latest')}
            className="rounded-[8px] border border-transparent bg-transparent py-1.5 px-2 text-[15px] font-medium text-[#52606b] hover:border-[#d6dcd8] hover:bg-white focus:border-[#204bc2] focus:bg-white focus:outline-none cursor-pointer"
          >
            {sortOptions.map((o) => (
              <option key={o.value} value={o.value}>
                {o.label}
              </option>
            ))}
          </select>
        </div>
      </div>

      {/* ── Product Grid (4 columns matching Figma 1:266–1:294) ── */}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-5">
        {isLoading ? (
          Array.from({ length: 8 }).map((_, i) => <ProductCardSkeleton key={i} />)
        ) : data?.items.length === 0 ? (
          <div className="col-span-full flex flex-col items-center justify-center rounded-[16px] border border-[#d6dcd8] bg-white py-20 px-6 text-center gap-3">
            <SearchX className="h-12 w-12 text-[#c8d2d9]" />
            <h3 className="text-xl font-bold text-[#15202c]">{t('products.no_products')}</h3>
            <p className="text-[15px] text-[#52606b]">{t('products.no_products_sub')}</p>
            <button
              type="button"
              onClick={() => setSearchParams({})}
              className="btn-primary mt-2 py-2.5 px-5 text-sm"
            >
              {t('products.reset_filters')}
            </button>
          </div>
        ) : (
          data?.items.map((p) => <ProductCard key={p.id} product={p} />)
        )}
      </div>

      {/* ── Pagination ── */}
      {data && data.totalPages > 1 && (
        <div className="mt-10 flex items-center justify-center gap-2">
          <button
            type="button"
            disabled={page <= 1}
            onClick={() => setParam('page', String(page - 1))}
            className="inline-flex h-10 w-10 items-center justify-center rounded-[8px] border border-[#d6dcd8] bg-white text-[#15202c] hover:bg-[#eaf0eb] disabled:opacity-40 disabled:cursor-not-allowed"
          >
            <PrevIcon className="h-4 w-4" />
          </button>

          {Array.from({ length: data.totalPages }, (_, i) => i + 1)
            .filter((p) => Math.abs(p - page) <= 2)
            .map((p) => (
              <button
                key={p}
                type="button"
                onClick={() => setParam('page', String(p))}
                className={`h-10 min-w-10 rounded-[8px] px-3 text-sm font-bold transition-all ${
                  p === page
                    ? 'bg-[#122130] text-white'
                    : 'border border-[#d6dcd8] bg-white text-[#15202c] hover:bg-[#eaf0eb]'
                }`}
              >
                {formatCount(p)}
              </button>
            ))}

          <button
            type="button"
            disabled={page >= data.totalPages}
            onClick={() => setParam('page', String(page + 1))}
            className="inline-flex h-10 w-10 items-center justify-center rounded-[8px] border border-[#d6dcd8] bg-white text-[#15202c] hover:bg-[#eaf0eb] disabled:opacity-40 disabled:cursor-not-allowed"
          >
            <NextIcon className="h-4 w-4" />
          </button>
        </div>
      )}
    </div>
  )
}
