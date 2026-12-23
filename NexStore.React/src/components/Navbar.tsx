import { Link, NavLink, useNavigate } from 'react-router-dom'
import { Menu, X, LogOut, Package, Store, Heart, User } from 'lucide-react'
import { useState, useRef, useEffect } from 'react'
import { useAuth } from '../context/AuthContext'
import { useCart } from '../context/CartContext'
import { useLanguage } from '../context/LanguageContext'
import { productService } from '../services/productService'
import type { Product } from '../types'
import { getProductImageUrl } from '../utils/getProductImageUrl'
import { Logo } from './Logo'

export function Navbar() {
  const { user, logout } = useAuth()
  const { cartCount, openCart } = useCart()
  const { language, isRTL, toggleLanguage, t, formatPrice, translateCategory } = useLanguage()
  const navigate = useNavigate()

  const [searchQuery, setSearchQuery] = useState('')
  const [searchResults, setSearchResults] = useState<Product[]>([])
  const [isSearching, setIsSearching] = useState(false)
  const [showResults, setShowResults] = useState(false)
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false)
  const [userMenuOpen, setUserMenuOpen] = useState(false)
  const searchRef = useRef<HTMLDivElement>(null)
  const userMenuRef = useRef<HTMLDivElement>(null)

  useEffect(() => {
    if (searchQuery.trim().length < 2) {
      setSearchResults([])
      setShowResults(false)
      return
    }
    const timer = setTimeout(async () => {
      setIsSearching(true)
      try {
        const data = await productService.search(searchQuery.trim(), 1, 5)
        setSearchResults(data.items)
        setShowResults(true)
      } catch {
        setSearchResults([])
      } finally {
        setIsSearching(false)
      }
    }, 250)
    return () => clearTimeout(timer)
  }, [searchQuery])

  useEffect(() => {
    const handler = (e: MouseEvent) => {
      if (searchRef.current && !searchRef.current.contains(e.target as Node)) {
        setShowResults(false)
      }
      if (userMenuRef.current && !userMenuRef.current.contains(e.target as Node)) {
        setUserMenuOpen(false)
      }
    }
    document.addEventListener('mousedown', handler)
    return () => document.removeEventListener('mousedown', handler)
  }, [])

  const handleSearch = (e: React.FormEvent) => {
    e.preventDefault()
    if (searchQuery.trim()) {
      setShowResults(false)
      setMobileMenuOpen(false)
      navigate(`/products?q=${encodeURIComponent(searchQuery.trim())}`)
    }
  }

  const handleLogout = () => {
    setUserMenuOpen(false)
    logout()
    navigate('/')
  }

  const navLinkClass = ({ isActive }: { isActive: boolean }) =>
    `relative inline-flex h-[84px] items-center px-3 text-[17px] font-bold transition-colors ${
      isActive
        ? 'text-[#15202c] after:absolute after:inset-x-3 after:bottom-0 after:h-[3px] after:rounded-t-full after:bg-[#122130]'
        : 'text-[#52606b] hover:text-[#15202c]'
    }`

  return (
    <header className="sticky top-0 z-50 border-b border-[#d6dcd8] bg-white/95 backdrop-blur-md">
      <div className="nx-container">
        <div className="flex h-[72px] md:h-[84px] items-center justify-between gap-4">
          {/* Brand + Main Nav Links (Right side in RTL matching Figma 1:108) */}
          <div className="flex items-center gap-7 shrink-0">
            <Link to="/" aria-label="NexStore Home" className="shrink-0">
              <Logo size="md" />
            </Link>

            <nav className="hidden md:flex items-center gap-3" aria-label="Main navigation">
              <NavLink to="/" end className={navLinkClass}>
                {t('nav.home')}
              </NavLink>
              <NavLink to="/products" className={navLinkClass}>
                {t('nav.store')}
              </NavLink>
              <NavLink to="/orders" className={navLinkClass}>
                {t('nav.orders')}
              </NavLink>
            </nav>
          </div>

          {/* Search Bar (Center matching Figma 1:119 — 435x44 bg-[#f8f9f6] rounded-[8px]) */}
          <div ref={searchRef} className="hidden md:block flex-1 max-w-[435px] relative">
            <form onSubmit={handleSearch}>
              <div className="relative flex items-center">
                <span
                  className={`pointer-events-none absolute top-1/2 -translate-y-1/2 ${
                    isRTL ? 'right-3.5' : 'left-3.5'
                  }`}
                >
                  <img src="/figma-icons/search.svg" alt="" className="block" />
                </span>
                <input
                  type="text"
                  value={searchQuery}
                  onChange={(e) => setSearchQuery(e.target.value)}
                  onFocus={() => searchResults.length > 0 && setShowResults(true)}
                  aria-label={t('nav.search_placeholder')}
                  placeholder={t('nav.search_placeholder')}
                  className={`h-[44px] w-full rounded-[8px] border border-transparent bg-[#f8f9f6] text-[15px] text-[#15202c] placeholder:text-[#52606b] transition-all focus:border-[#d6dcd8] focus:bg-white focus:outline-none focus:ring-2 focus:ring-[#204bc2]/15 ${
                    isRTL ? 'pr-11 pl-4' : 'pl-11 pr-4'
                  }`}
                />
                {isSearching && (
                  <span
                    className={`absolute top-1/2 -translate-y-1/2 h-4 w-4 rounded-full border-2 border-[#204bc2] border-t-transparent animate-spin ${
                      isRTL ? 'left-3.5' : 'right-3.5'
                    }`}
                  />
                )}
              </div>
            </form>

            {/* Instant Search Autocomplete Dropdown */}
            {showResults && searchResults.length > 0 && (
              <div className="absolute top-full inset-x-0 mt-2 overflow-hidden rounded-[12px] border border-[#d6dcd8] bg-white shadow-xl z-50">
                {searchResults.map((p) => (
                  <Link
                    key={p.id}
                    to={`/products/${p.id}`}
                    onClick={() => {
                      setShowResults(false)
                      setSearchQuery('')
                    }}
                    className="flex items-center gap-3 px-4 py-3 hover:bg-[#f8f9f6] transition-colors border-b border-[#f0f3f1] last:border-b-0"
                  >
                    <div className="h-11 w-11 rounded-[8px] bg-[#f8f9f6] overflow-hidden shrink-0 border border-[#eaf0eb]">
                      {p.imageUrl && (
                        <img
                          src={getProductImageUrl(p.imageUrl)}
                          alt={p.name}
                          className="h-full w-full object-cover"
                        />
                      )}
                    </div>
                    <div className="min-w-0 flex-1">
                      <p className="font-latin text-sm font-bold text-[#15202c] truncate">{p.name}</p>
                      <p className="text-xs text-[#52606b]">{translateCategory(p.categoryName)}</p>
                    </div>
                    <span className="text-sm font-bold text-[#204bc2] shrink-0">
                      {formatPrice(p.price)}
                    </span>
                  </Link>
                ))}
                <Link
                  to={`/products?q=${encodeURIComponent(searchQuery)}`}
                  onClick={() => setShowResults(false)}
                  className="block bg-[#f8f9f6] px-4 py-2.5 text-center text-xs font-bold text-[#204bc2] hover:bg-[#eaf0eb] transition-colors"
                >
                  {isRTL ? 'عرض كل نتائج البحث ←' : 'View all search results →'}
                </Link>
              </div>
            )}
          </div>

          {/* Icon Actions (Left side in RTL matching Figma 1:124–1:134: Account, Wishlist, Bag + Lang Switch) */}
          <div className="flex items-center gap-1 sm:gap-1.5 shrink-0">
            {/* Compact Language Pill */}
            <button
              onClick={toggleLanguage}
              className="inline-flex h-9 items-center justify-center rounded-full border border-[#d6dcd8] bg-[#f8f9f6] px-2.5 text-xs font-bold text-[#15202c] hover:bg-[#eaf0eb] transition-colors"
              title={language === 'ar' ? 'Switch to English' : 'التحويل إلى العربية'}
            >
              {language === 'ar' ? 'EN' : 'عربي'}
            </button>

            {/* Account Icon / Menu */}
            <div ref={userMenuRef} className="relative">
              {user ? (
                <>
                  <button
                    onClick={() => setUserMenuOpen((v) => !v)}
                    aria-label={t('nav.profile')}
                    className="relative inline-flex h-[44px] w-[44px] items-center justify-center rounded-[10px] hover:bg-[#f8f9f6] transition-colors"
                    title={user.name}
                  >
                    <img src="/figma-icons/user.svg" alt="" className="block" />
                    <span className="absolute bottom-2 right-2 h-2 w-2 rounded-full bg-[#176240] ring-2 ring-white" />
                  </button>

                  {userMenuOpen && (
                    <div
                      className={`absolute top-full mt-2 w-52 rounded-[12px] border border-[#d6dcd8] bg-white py-1.5 shadow-xl z-50 ${
                        isRTL ? 'left-0' : 'right-0'
                      }`}
                    >
                      <div className="px-4 py-2.5 border-b border-[#eaf0eb]">
                        <p className="text-sm font-bold text-[#15202c] truncate">{user.name}</p>
                        <p className="text-xs text-[#52606b] truncate font-latin">{user.email}</p>
                      </div>
                      <Link
                        to="/account"
                        onClick={() => setUserMenuOpen(false)}
                        className="flex items-center gap-2.5 px-4 py-2.5 text-sm font-medium text-[#15202c] hover:bg-[#f8f9f6]"
                      >
                        <User className="w-4 h-4 text-[#52606b]" /> {t('nav.profile')}
                      </Link>
                      <Link
                        to="/orders"
                        onClick={() => setUserMenuOpen(false)}
                        className="flex items-center gap-2.5 px-4 py-2.5 text-sm font-medium text-[#15202c] hover:bg-[#f8f9f6]"
                      >
                        <Package className="w-4 h-4 text-[#52606b]" /> {t('nav.orders')}
                      </Link>
                      <Link
                        to="/wishlist"
                        onClick={() => setUserMenuOpen(false)}
                        className="flex items-center gap-2.5 px-4 py-2.5 text-sm font-medium text-[#15202c] hover:bg-[#f8f9f6]"
                      >
                        <Heart className="w-4 h-4 text-[#52606b]" /> {t('nav.wishlist')}
                      </Link>
                      <Link
                        to="/seller"
                        onClick={() => setUserMenuOpen(false)}
                        className="flex items-center gap-2.5 px-4 py-2.5 text-sm font-medium text-[#15202c] hover:bg-[#f8f9f6]"
                      >
                        <Store className="w-4 h-4 text-[#52606b]" /> {t('nav.seller')}
                      </Link>
                      <div className="my-1 border-t border-[#eaf0eb]" />
                      <button
                        onClick={handleLogout}
                        className="flex w-full items-center gap-2.5 px-4 py-2.5 text-sm font-semibold text-red-600 hover:bg-red-50"
                      >
                        <LogOut className="w-4 h-4" /> {t('nav.logout')}
                      </button>
                    </div>
                  )}
                </>
              ) : (
                <Link
                  to="/login"
                  aria-label={t('nav.login')}
                  title={t('nav.login')}
                  className="inline-flex h-[44px] w-[44px] items-center justify-center rounded-[10px] hover:bg-[#f8f9f6] transition-colors"
                >
                  <img src="/figma-icons/user.svg" alt="" className="block" />
                </Link>
              )}
            </div>

            {/* Wishlist Icon */}
            <Link
              to="/wishlist"
              aria-label={t('nav.wishlist')}
              title={t('nav.wishlist')}
              className="inline-flex h-[44px] w-[44px] items-center justify-center rounded-[10px] hover:bg-[#f8f9f6] transition-colors"
            >
              <img src="/figma-icons/heart-nav.svg" alt="" className="block" />
            </Link>

            {/* Shopping Bag Icon */}
            <button
              onClick={openCart}
              aria-label={t('nav.cart')}
              title={t('nav.cart')}
              className="relative inline-flex h-[44px] w-[44px] items-center justify-center rounded-[10px] hover:bg-[#f8f9f6] transition-colors"
            >
              <img src="/figma-icons/bag.svg" alt="" className="block" />
              {cartCount > 0 && (
                <span className="absolute top-1.5 right-1.5 inline-flex h-[18px] min-w-[18px] items-center justify-center rounded-full bg-[#204bc2] px-1 text-[10px] font-bold text-white shadow-sm">
                  {cartCount > 99 ? '99+' : cartCount}
                </span>
              )}
            </button>

            {/* Mobile Hamburger */}
            <button
              onClick={() => setMobileMenuOpen((v) => !v)}
              aria-label="Toggle menu"
              className="inline-flex md:hidden h-[44px] w-[44px] items-center justify-center rounded-[10px] text-[#15202c] hover:bg-[#f8f9f6]"
            >
              {mobileMenuOpen ? <X className="h-5 w-5" /> : <Menu className="h-5 w-5" />}
            </button>
          </div>
        </div>

        {/* Mobile Drawer Menu */}
        {mobileMenuOpen && (
          <div className="md:hidden border-t border-[#d6dcd8] py-4 space-y-3">
            <form onSubmit={handleSearch}>
              <div className="relative flex items-center">
                <span
                  className={`pointer-events-none absolute top-1/2 -translate-y-1/2 ${
                    isRTL ? 'right-3.5' : 'left-3.5'
                  }`}
                >
                  <img src="/figma-icons/search.svg" alt="" className="block" />
                </span>
                <input
                  type="text"
                  value={searchQuery}
                  onChange={(e) => setSearchQuery(e.target.value)}
                  placeholder={t('nav.search_placeholder')}
                  className={`h-[44px] w-full rounded-[8px] border border-[#d6dcd8] bg-[#f8f9f6] text-[15px] text-[#15202c] focus:bg-white focus:outline-none ${
                    isRTL ? 'pr-11 pl-4' : 'pl-11 pr-4'
                  }`}
                />
              </div>
            </form>

            <div className="grid gap-1">
              <Link
                to="/"
                onClick={() => setMobileMenuOpen(false)}
                className="rounded-[8px] px-3 py-2.5 text-[16px] font-bold text-[#15202c] hover:bg-[#eaf0eb]"
              >
                {t('nav.home')}
              </Link>
              <Link
                to="/products"
                onClick={() => setMobileMenuOpen(false)}
                className="rounded-[8px] px-3 py-2.5 text-[16px] font-bold text-[#15202c] hover:bg-[#eaf0eb]"
              >
                {t('nav.store')}
              </Link>
              <Link
                to="/cart"
                onClick={() => setMobileMenuOpen(false)}
                className="rounded-[8px] px-3 py-2.5 text-[16px] font-bold text-[#15202c] hover:bg-[#eaf0eb]"
              >
                {t('nav.cart')}
              </Link>
              <Link
                to="/orders"
                onClick={() => setMobileMenuOpen(false)}
                className="rounded-[8px] px-3 py-2.5 text-[16px] font-bold text-[#15202c] hover:bg-[#eaf0eb]"
              >
                {t('nav.orders')}
              </Link>
              <Link
                to="/wishlist"
                onClick={() => setMobileMenuOpen(false)}
                className="rounded-[8px] px-3 py-2.5 text-[16px] font-bold text-[#15202c] hover:bg-[#eaf0eb]"
              >
                {t('nav.wishlist')}
              </Link>
              <Link
                to="/seller"
                onClick={() => setMobileMenuOpen(false)}
                className="rounded-[8px] px-3 py-2.5 text-[16px] font-bold text-[#52606b] hover:bg-[#eaf0eb]"
              >
                {t('nav.seller')}
              </Link>
            </div>

            {!user && (
              <div className="grid grid-cols-2 gap-2 pt-2 border-t border-[#eaf0eb]">
                <Link
                  to="/login"
                  onClick={() => setMobileMenuOpen(false)}
                  className="btn-secondary py-2.5 text-sm"
                >
                  {t('nav.login')}
                </Link>
                <Link
                  to="/register"
                  onClick={() => setMobileMenuOpen(false)}
                  className="btn-primary py-2.5 text-sm"
                >
                  {t('nav.register')}
                </Link>
              </div>
            )}
          </div>
        )}
      </div>
    </header>
  )
}
