import React, { createContext, useContext, useState, useEffect } from 'react'

export type Language = 'ar' | 'en'

interface LanguageContextType {
  language: Language
  isRTL: boolean
  setLanguage: (lang: Language) => void
  toggleLanguage: () => void
  t: (key: string) => string
  formatPrice: (price: number) => string
  formatCount: (count: number) => string
  translateCategory: (categoryName?: string | null) => string
}

const categoryMapAr: Record<string, string> = {
  'صوتيات': 'صوتيات',
  'Headphones & Audio': 'صوتيات',
  'Audio': 'صوتيات',
  'حواسيب': 'حواسيب',
  'Laptops': 'حواسيب',
  'Computers': 'حواسيب',
  'هواتف': 'هواتف',
  'Smartphones': 'هواتف',
  'Phones': 'هواتف',
  'ساعات ذكية': 'ساعات ذكية',
  'Smart Watches': 'ساعات ذكية',
  'Wearables': 'ساعات ذكية',
  'أجهزة لوحية': 'أجهزة لوحية',
  'Tablets': 'أجهزة لوحية',
  'ألعاب': 'ألعاب',
  'Gaming': 'ألعاب',
  'إكسسوارات': 'إكسسوارات',
  'Accessories': 'إكسسوارات',
}

const categoryMapEn: Record<string, string> = {
  'صوتيات': 'Audio',
  'Headphones & Audio': 'Audio',
  'Audio': 'Audio',
  'حواسيب': 'Computers',
  'Laptops': 'Computers',
  'Computers': 'Computers',
  'هواتف': 'Phones',
  'Smartphones': 'Phones',
  'Phones': 'Phones',
  'ساعات ذكية': 'Smart Watches',
  'Smart Watches': 'Smart Watches',
  'Wearables': 'Smart Watches',
  'أجهزة لوحية': 'Tablets',
  'Tablets': 'Tablets',
  'ألعاب': 'Gaming',
  'Gaming': 'Gaming',
  'إكسسوارات': 'Accessories',
  'Accessories': 'Accessories',
}

const translations: Record<Language, Record<string, string>> = {
  ar: {
    // Navbar & Header (Exact Figma NexStore labels)
    'nav.home': 'الرئيسية',
    'nav.store': 'المتجر',
    'nav.all_products': 'كل المنتجات',
    'nav.laptops': 'حواسيب',
    'nav.phones': 'هواتف',
    'nav.audio': 'صوتيات',
    'nav.watches': 'ساعات ذكية',
    'nav.gaming': 'ألعاب',
    'nav.search_placeholder': 'ابحث عن منتج',
    'nav.cart': 'سلة التسوق',
    'nav.login': 'تسجيل الدخول',
    'nav.register': 'إنشاء حساب',
    'nav.profile': 'حسابي',
    'nav.orders': 'طلباتي',
    'nav.seller': 'مركز البائع',
    'nav.wishlist': 'المفضّلة',
    'nav.logout': 'تسجيل الخروج',

    // Home Page (Exact Figma 1:107)
    'home.hero_eyebrow': 'QuietTone Wireless',
    'home.hero_title_1': 'اسمع يومك',
    'home.hero_title_2': 'بطريقتك.',
    'home.hero_lead': 'سماعات لاسلكية للعمل والموسيقى، أينما كنت.',
    'home.hero_cta': 'اكتشف السماعة',
    'home.shop_by_cat': 'تسوّق حسب الفئة',
    'home.store_picks': 'اختيارات المتجر',
    'home.all_products_link': 'كل المنتجات',
    'home.more_arrivals': 'وصل حديثاً للمتجر',
    'home.promo_badge': 'عرض حصري',
    'home.promo_text': 'استخدم كود الخصم NEX10 عند الدفع واحصل على خصم فوري 10% + شحن مجاني لجميع المحافظات',
    'home.promo_cta': 'تسوّق الآن',

    // Catalog & Products (Exact Figma 1:210)
    'products.all': 'كل المنتجات',
    'products.filter_all': 'الكل',
    'products.search_results': 'نتائج البحث:',
    'products.found_unit': 'منتجات',
    'products.found_one': 'منتج واحد',
    'products.sort_latest': 'ترتيب حسب الأحدث',
    'products.sort_price_asc': 'السعر: من الأقل للأعلى',
    'products.sort_price_desc': 'السعر: من الأعلى للأقل',
    'products.sort_name_asc': 'الاسم: أ – ي',
    'products.no_products': 'لم يتم العثور على منتجات مطابقة',
    'products.no_products_sub': 'جرّب البحث بكلمة أخرى أو اختيار فئة مختلفة',
    'products.reset_filters': 'عرض كل المنتجات',

    // Product Card & Details (Exact Figma 1:298)
    'product.home': 'الرئيسية',
    'product.store': 'المتجر',
    'product.details_crumb': 'تفاصيل المنتج',
    'product.available': 'متوفّر',
    'product.low_stock': 'كمية محدودة',
    'product.out_of_stock': 'نفد المخزون',
    'product.about': 'عن المنتج',
    'product.description': 'عن المنتج',
    'product.no_description': 'لا يوجد وصف تفصيلي متاح لهذا المنتج حالياً.',
    'product.quantity': 'الكمية',
    'product.add_to_cart': 'أضف إلى السلة',
    'product.quick_add': 'أضف للسلة',
    'product.added': 'تمت الإضافة للسلة',
    'product.continue_shopping': 'متابعة التسوّق',
    'product.related': 'منتجات مشابهة قد تعجبك',
    'product.reviews': 'تقييمات المشترين',
    'product.reviews_note': 'تقييمات حقيقية موثّقة من عملاء قاموا بشراء المنتج.',
    'product.no_reviews': 'لم يُنشر أي تقييم بعد.',
    'product.published_reviews': 'تقييمات',
    'product.write_review': 'أضف تقييمك',
    'product.rating_label': 'تقييمك للمنتج',
    'product.review_title_ph': 'عنوان التقييم (اختياري)',
    'product.review_comment_ph': 'شاركنا تجربتك مع المنتج...',
    'product.submit_review': 'إرسال التقييم',
    'product.submitting_review': 'جارٍ الإرسال...',
    'product.verified_purchase': 'شراء مؤكد',
    'product.review_pending': 'تقييمك قيد المراجعة حالياً وسيُنشر بعد الاعتماد.',
    'product.review_approved': 'لقد قمت بتقييم هذا المنتج مسبقاً.',
    'product.review_rejected': 'تم رفض التقييم السابق، يمكنك تعديله وإعادة إرساله.',
    'product.review_must_buy': 'أكمل طلب شراء لهذا المنتج لتتمكن من إضافة تقييم موثّق.',

    // Cart Page & Drawer (Exact Figma 1:359)
    'cart.title': 'سلة التسوق',
    'cart.summary': 'ملخص السلة',
    'cart.subtotal': 'المجموع الفرعي',
    'cart.shipping': 'الشحن',
    'cart.free': 'مجاني',
    'cart.items_count': 'منتجات',
    'cart.one_piece': 'قطعة واحدة',
    'cart.pieces': 'قطع',
    'cart.login_prompt': 'سجّل الدخول لعرض سلة التسوق الخاصة بك',
    'cart.btn_login': 'تسجيل الدخول',
    'cart.empty': 'سلة التسوق فارغة حالياً',
    'cart.browse': 'تصفّح المتجر',
    'cart.total': 'الإجمالي',
    'cart.checkout': 'متابعة الشراء',
    'cart.view_full': 'عرض السلة كاملة',
    'cart.continue': 'متابعة التسوّق',

    // Checkout (Exact Figma 1:420)
    'checkout.title': 'إتمام الشراء',
    'checkout.shipping_info': 'بيانات الشحن',
    'checkout.full_name': 'الاسم الكامل',
    'checkout.phone': 'رقم الهاتف',
    'checkout.city': 'المدينة',
    'checkout.address': 'العنوان',
    'checkout.stripe_note': 'تُكمل الدفع عبر Stripe.',
    'checkout.btn_pay': 'الانتقال للدفع',
    'checkout.processing': 'جارٍ التجهيز...',
    'checkout.empty_cart': 'سلة التسوق فارغة',
    'checkout.empty_cart_sub': 'أضف منتجات للسلة قبل إتمام الشراء',

    // Login Page
    'login.title': 'تسجيل الدخول',
    'login.subtitle': 'أهلاً بك في NexStore! سجّل دخولك لمتابعة طلباتك ومشترياتك المفضلة',
    'login.email': 'البريد الإلكتروني',
    'login.password': 'كلمة المرور',
    'login.remember_me': 'تذكر بياناتي على هذا الجهاز',
    'login.btn_submit': 'تسجيل الدخول',
    'login.btn_submitting': 'جارٍ الدخول...',
    'login.no_account': 'ليس لديك حساب؟',
    'login.create_account': 'إنشاء حساب جديد',
    'login.demo_admin': 'تجربة سريعة: حساب تجريبي جاهز',
    'login.quick_test': 'للتجربة السريعة:',

    // OTP
    'otp.badge': 'تأكيد البريد الإلكتروني',
    'otp.title': 'أدخل رمز التحقق',
    'otp.subtitle': 'أرسلنا رمزاً مكوّناً من 6 أرقام إلى',
    'otp.btn_verify': 'تأكيد الرمز والمتابعة',
    'otp.btn_verifying': 'جارٍ التحقق...',
    'otp.change_email': 'استخدام بريد إلكتروني آخر',
    'otp.resend': 'إعادة إرسال الرمز',
    'otp.resend_in': 'إعادة الإرسال خلال',
    'otp.dev_code': 'كود التجربة:',
    'otp.autofill': 'تعبئة تلقائية',

    // Register Page
    'reg.title': 'إنشاء حساب',
    'reg.subtitle': 'انضم إلى NexStore وتسوق أحدث الأجهزة الأصلية بتوصيل سريع',
    'reg.name': 'الاسم الكامل',
    'reg.phone': 'رقم الهاتف',
    'reg.city': 'المدينة',
    'reg.address': 'العنوان بالتفصيل',
    'reg.confirm_password': 'تأكيد كلمة المرور',
    'reg.btn_submit': 'إنشاء الحساب',
    'reg.have_account': 'لديك حساب بالفعل؟',
    'reg.sign_in': 'تسجيل الدخول',

    // Shopping perks banner
    'perks.deals_title': 'عروض حصرية وكوبونات خصم',
    'perks.deals_desc': 'استمتع بأفضل الأسعار وكوبون NEX10 لخصم 10% على مشترياتك.',
    'perks.delivery_title': 'شحن مجاني وسريع لباب البيت',
    'perks.delivery_desc': 'توصيل آمن لجميع المحافظات مع تتبع حالة الطلب خطوة بخطوة.',
    'perks.warranty_title': 'منتجات أصلية بضمان رسمي',
    'perks.warranty_desc': 'أجهزة مختارة بعناية من أشهر العلامات العالمية مع ضمان معتمد.',

    'common.currency': 'ج.م',
    'common.items': 'منتجات',
  },
  en: {
    'nav.home': 'Home',
    'nav.store': 'Store',
    'nav.all_products': 'All Products',
    'nav.laptops': 'Computers',
    'nav.phones': 'Phones',
    'nav.audio': 'Audio',
    'nav.watches': 'Smart Watches',
    'nav.gaming': 'Gaming',
    'nav.search_placeholder': 'Search for a product',
    'nav.cart': 'Shopping Cart',
    'nav.login': 'Sign in',
    'nav.register': 'Create account',
    'nav.profile': 'My Account',
    'nav.orders': 'My Orders',
    'nav.seller': 'Seller Center',
    'nav.wishlist': 'Wishlist',
    'nav.logout': 'Sign out',

    'home.hero_eyebrow': 'QuietTone Wireless',
    'home.hero_title_1': 'Hear your day',
    'home.hero_title_2': 'your way.',
    'home.hero_lead': 'Wireless headphones for work and music, wherever you go.',
    'home.hero_cta': 'Discover headphones',
    'home.shop_by_cat': 'Shop by category',
    'home.store_picks': 'Store picks',
    'home.all_products_link': 'All products',
    'home.more_arrivals': 'New arrivals',
    'home.promo_badge': 'Special Offer',
    'home.promo_text': 'Use promo code NEX10 at checkout for 10% off + free nationwide shipping',
    'home.promo_cta': 'Shop now',

    'products.all': 'All Products',
    'products.filter_all': 'All',
    'products.search_results': 'Search results:',
    'products.found_unit': 'products',
    'products.found_one': '1 product',
    'products.sort_latest': 'Sort by newest',
    'products.sort_price_asc': 'Price: Low to High',
    'products.sort_price_desc': 'Price: High to Low',
    'products.sort_name_asc': 'Name: A – Z',
    'products.no_products': 'No matching products found',
    'products.no_products_sub': 'Try searching with a different keyword or switching category',
    'products.reset_filters': 'Show all products',

    'product.home': 'Home',
    'product.store': 'Store',
    'product.details_crumb': 'Product details',
    'product.available': 'In stock',
    'product.low_stock': 'Low stock',
    'product.out_of_stock': 'Out of stock',
    'product.about': 'About this product',
    'product.description': 'About this product',
    'product.no_description': 'No detailed description available for this product.',
    'product.quantity': 'Quantity',
    'product.add_to_cart': 'Add to cart',
    'product.quick_add': 'Add to cart',
    'product.added': 'Added to cart',
    'product.continue_shopping': 'Continue shopping',
    'product.related': 'Similar products you may like',
    'product.reviews': 'Customer reviews',
    'product.reviews_note': 'Verified reviews from customers who purchased this product.',
    'product.no_reviews': 'No reviews published yet.',
    'product.published_reviews': 'reviews',
    'product.write_review': 'Write a review',
    'product.rating_label': 'Your rating',
    'product.review_title_ph': 'Review title (optional)',
    'product.review_comment_ph': 'What did you think about this product?',
    'product.submit_review': 'Submit review',
    'product.submitting_review': 'Submitting…',
    'product.verified_purchase': 'Verified purchase',
    'product.review_pending': 'Your review is awaiting moderation.',
    'product.review_approved': 'You have already reviewed this product.',
    'product.review_rejected': 'Your last review was rejected. You may edit and resubmit it.',
    'product.review_must_buy': 'Complete a purchase of this product to write a verified review.',

    'cart.title': 'Shopping Cart',
    'cart.summary': 'Cart summary',
    'cart.subtotal': 'Subtotal',
    'cart.shipping': 'Shipping',
    'cart.free': 'Free',
    'cart.items_count': 'items',
    'cart.one_piece': '1 item',
    'cart.pieces': 'items',
    'cart.login_prompt': 'Sign in to view your shopping cart',
    'cart.btn_login': 'Sign in',
    'cart.empty': 'Your shopping cart is empty',
    'cart.browse': 'Explore Store',
    'cart.total': 'Total',
    'cart.checkout': 'Continue to checkout',
    'cart.view_full': 'View full cart',
    'cart.continue': 'Continue shopping',

    'checkout.title': 'Checkout',
    'checkout.shipping_info': 'Shipping details',
    'checkout.full_name': 'Full name',
    'checkout.phone': 'Phone number',
    'checkout.city': 'City',
    'checkout.address': 'Address',
    'checkout.stripe_note': 'Payment is completed via Stripe.',
    'checkout.btn_pay': 'Continue to payment',
    'checkout.processing': 'Processing...',
    'checkout.empty_cart': 'Your cart is empty',
    'checkout.empty_cart_sub': 'Add products to your cart before checking out',

    'login.title': 'Sign in',
    'login.subtitle': 'Welcome back to NexStore! Access your orders, wishlist, and tech deals',
    'login.email': 'Email address',
    'login.password': 'Password',
    'login.remember_me': 'Remember my email',
    'login.btn_submit': 'Sign in',
    'login.btn_submitting': 'Signing in...',
    'login.no_account': "Don't have an account?",
    'login.create_account': 'Create a new account',
    'login.demo_admin': 'Quick Demo Account',
    'login.quick_test': 'Quick Demo:',

    'otp.badge': 'Email verification',
    'otp.title': 'Enter verification code',
    'otp.subtitle': 'We sent a 6-digit code to',
    'otp.btn_verify': 'Verify & continue',
    'otp.btn_verifying': 'Verifying...',
    'otp.change_email': 'Use a different email',
    'otp.resend': 'Resend code',
    'otp.resend_in': 'Resend in',
    'otp.dev_code': 'Dev Code:',
    'otp.autofill': 'Auto-fill',

    'reg.title': 'Create account',
    'reg.subtitle': 'Join NexStore for authentic electronics and fast delivery',
    'reg.name': 'Full name',
    'reg.phone': 'Phone number',
    'reg.city': 'City',
    'reg.address': 'Detailed address',
    'reg.confirm_password': 'Confirm password',
    'reg.btn_submit': 'Create account',
    'reg.have_account': 'Already have an account?',
    'reg.sign_in': 'Sign in',

    'perks.deals_title': 'Exclusive Deals & Coupons',
    'perks.deals_desc': 'Enjoy competitive prices plus 10% off with code NEX10.',
    'perks.delivery_title': 'Free & Fast Doorstep Shipping',
    'perks.delivery_desc': 'Tracked delivery straight from checkout to unboxing.',
    'perks.warranty_title': 'Official Manufacturer Warranty',
    'perks.warranty_desc': '100% genuine electronics backed by authorized warranty.',

    'common.currency': 'EGP',
    'common.items': 'items',
  },
}

const LanguageContext = createContext<LanguageContextType | undefined>(undefined)

export function LanguageProvider({ children }: { children: React.ReactNode }) {
  const [language, setLanguageState] = useState<Language>(() => {
    const saved = localStorage.getItem('nexstore_lang') as Language
    return saved === 'en' ? 'en' : 'ar'
  })

  const isRTL = language === 'ar'

  useEffect(() => {
    document.documentElement.dir = isRTL ? 'rtl' : 'ltr'
    document.documentElement.lang = language
    document.body.style.fontFamily = isRTL
      ? "'Cairo', 'Inter', system-ui, -apple-system, sans-serif"
      : "'Inter', 'Cairo', system-ui, -apple-system, sans-serif"
    localStorage.setItem('nexstore_lang', language)
  }, [language, isRTL])

  const setLanguage = (lang: Language) => setLanguageState(lang)
  const toggleLanguage = () => setLanguageState((prev) => (prev === 'ar' ? 'en' : 'ar'))

  const t = (key: string): string => {
    return translations[language][key] || translations['en'][key] || key
  }

  const formatPrice = (price: number): string => {
    if (isRTL) {
      return `${price.toLocaleString('ar-EG', { minimumFractionDigits: 0, maximumFractionDigits: 2 })} ج.م`
    }
    return `${price.toLocaleString('en-US', { minimumFractionDigits: 0, maximumFractionDigits: 2 })} EGP`
  }

  const formatCount = (count: number): string => {
    return isRTL ? count.toLocaleString('ar-EG') : count.toLocaleString('en-US')
  }

  const translateCategory = (categoryName?: string | null): string => {
    if (!categoryName) return ''
    const trimmed = categoryName.trim()
    return isRTL ? categoryMapAr[trimmed] || trimmed : categoryMapEn[trimmed] || trimmed
  }

  return (
    <LanguageContext.Provider
      value={{
        language,
        isRTL,
        setLanguage,
        toggleLanguage,
        t,
        formatPrice,
        formatCount,
        translateCategory,
      }}
    >
      {children}
    </LanguageContext.Provider>
  )
}

export function useLanguage() {
  const context = useContext(LanguageContext)
  if (!context) {
    throw new Error('useLanguage must be used within a LanguageProvider')
  }
  return context
}
