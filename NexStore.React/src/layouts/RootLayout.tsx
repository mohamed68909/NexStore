import { Outlet, Link } from 'react-router-dom'
import { Navbar } from '../components/Navbar'
import { CartDrawer } from '../components/CartDrawer'
import { useLanguage } from '../context/LanguageContext'

export function RootLayout() {
  const { t } = useLanguage()

  return (
    <div className="min-h-screen flex flex-col bg-[#f8f9f6] text-[#15202c]">
      <Navbar />
      <CartDrawer />

      <main className="flex-1">
        <Outlet />
      </main>

      {/* Minimal Storefront Footer matching Figma 1:207–1:209 */}
      <footer className="mt-16 pb-8">
        <div className="nx-container">
          <div className="border-t border-[#d6dcd8] pt-5 flex flex-wrap items-center justify-between gap-4">
            <div className="flex items-center gap-6 text-[16px] text-[#52606b]">
              <Link to="/seller" className="hover:text-[#15202c] transition-colors">
                {t('nav.seller')}
              </Link>
              <Link to="/products" className="hidden sm:inline hover:text-[#15202c] transition-colors">
                {t('nav.store')}
              </Link>
              <Link to="/orders" className="hidden sm:inline hover:text-[#15202c] transition-colors">
                {t('nav.orders')}
              </Link>
            </div>

            <Link
              to="/"
              dir="ltr"
              className="font-latin text-[18px] font-bold leading-[23px] text-[#52606b] hover:text-[#15202c] transition-colors"
            >
              NexStore
            </Link>
          </div>
        </div>
      </footer>
    </div>
  )
}
