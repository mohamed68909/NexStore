import { useState, useEffect, useRef } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import {
  Mail,
  Lock,
  Eye,
  EyeOff,
  ArrowRight,
  ArrowLeft,
  Truck,
  RotateCcw,
  Sparkles,
  Tag,
  ShieldCheck,
  CheckCircle2,
  Globe,
} from 'lucide-react'
import { useAuth } from '../../context/AuthContext'
import { useLanguage } from '../../context/LanguageContext'
import { authService } from '../../services/authService'
import { Logo } from '../../components/Logo'
import toast from 'react-hot-toast'

export default function LoginPage() {
  const { login } = useAuth()
  const { t, language, isRTL, toggleLanguage } = useLanguage()
  const navigate = useNavigate()

  // Form states
  const [form, setForm] = useState({
    email: localStorage.getItem('nexstore_remembered_email') || '',
    password: '',
  })
  const [rememberMe, setRememberMe] = useState(
    Boolean(localStorage.getItem('nexstore_remembered_email'))
  )
  const [showPass, setShowPass] = useState(false)
  const [isLoading, setIsLoading] = useState(false)
  const [errorMessage, setErrorMessage] = useState('')

  // OTP states
  const [pendingEmail, setPendingEmail] = useState('')
  const [devOtp, setDevOtp] = useState<string | null>(null)
  const [otpDigits, setOtpDigits] = useState(['', '', '', '', '', ''])
  const [resendCooldown, setResendCooldown] = useState(0)
  const otpInputRefs = useRef<(HTMLInputElement | null)[]>([])

  useEffect(() => {
    if (resendCooldown <= 0) return
    const timer = setInterval(() => {
      setResendCooldown((prev) => prev - 1)
    }, 1000)
    return () => clearInterval(timer)
  }, [resendCooldown])

  useEffect(() => {
    if (pendingEmail && otpInputRefs.current[0]) {
      otpInputRefs.current[0].focus()
    }
  }, [pendingEmail])

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    setErrorMessage('')
    setIsLoading(true)

    if (rememberMe) {
      localStorage.setItem('nexstore_remembered_email', form.email.trim())
    } else {
      localStorage.removeItem('nexstore_remembered_email')
    }

    try {
      const challenge = await authService.login({
        email: form.email.trim(),
        password: form.password,
      })

      setPendingEmail(challenge.email)
      if (challenge.devOtp) {
        setDevOtp(challenge.devOtp)
      }
      setOtpDigits(['', '', '', '', '', ''])
      setResendCooldown(60)
      toast.success(language === 'ar' ? 'تم إرسال كود الدخول!' : 'Sign-in code sent!')
    } catch (err: any) {
      const msg =
        err?.response?.data?.message ||
        (typeof err?.response?.data === 'string' ? err.response.data : null) ||
        (language === 'ar' ? 'فشل تسجيل الدخول. تأكد من البريد وكلمة المرور.' : 'Login failed. Please check credentials.')
      setErrorMessage(msg)
      toast.error(msg)
    } finally {
      setIsLoading(false)
    }
  }

  const handleOtpChange = (index: number, value: string) => {
    const cleaned = value.replace(/\D/g, '')

    if (cleaned.length > 1) {
      const pasteDigits = cleaned.slice(0, 6).split('')
      const next = [...otpDigits]
      pasteDigits.forEach((d, i) => {
        if (i < 6) next[i] = d
      })
      setOtpDigits(next)
      const nextFocus = Math.min(pasteDigits.length, 5)
      otpInputRefs.current[nextFocus]?.focus()
      return
    }

    const next = [...otpDigits]
    next[index] = cleaned
    setOtpDigits(next)

    if (cleaned && index < 5) {
      otpInputRefs.current[index + 1]?.focus()
    }
  }

  const handleOtpKeyDown = (index: number, e: React.KeyboardEvent<HTMLInputElement>) => {
    if (e.key === 'Backspace' && !otpDigits[index] && index > 0) {
      otpInputRefs.current[index - 1]?.focus()
    }
  }

  const handleVerifyOtp = async (e?: React.FormEvent) => {
    if (e) e.preventDefault()
    const fullOtp = otpDigits.join('')
    if (fullOtp.length !== 6) {
      toast.error(language === 'ar' ? 'يرجى إدخال الـ 6 أرقام كاملة' : 'Please enter all 6 digits.')
      return
    }

    setErrorMessage('')
    setIsLoading(true)
    try {
      const user = await authService.verifyLoginOtp(pendingEmail, fullOtp)
      login(user)
      toast.success(language === 'ar' ? `أهلاً بك مجدداً، ${user.name}!` : `Welcome back, ${user.name}!`)
      navigate('/')
    } catch (err: any) {
      const msg =
        err?.response?.data?.message ||
        (typeof err?.response?.data === 'string' ? err.response.data : null) ||
        (language === 'ar' ? 'رمز التحقق غير صحيح أو منتهي الصلاحية.' : 'Invalid or expired code.')
      setErrorMessage(msg)
      toast.error(msg)
    } finally {
      setIsLoading(false)
    }
  }

  const fillDemoAdmin = () => {
    setForm({
      email: 'admin@nexstore.com',
      password: 'Admin@123456',
    })
    setErrorMessage('')
  }

  const ArrowIcon = isRTL ? ArrowLeft : ArrowRight

  return (
    <div className="min-h-[calc(100vh-4rem)] flex items-center justify-center p-4 sm:p-6 lg:p-8">
      <div className="w-full max-w-5xl rounded-3xl overflow-hidden shadow-2xl border border-slate-200/80 bg-white grid lg:grid-cols-12 min-h-[580px]">
        {/* ── Left Side: E-Commerce Shopping Showcase (Desktop) ── */}
        <div className="hidden lg:flex lg:col-span-5 bg-gradient-to-br from-slate-950 via-slate-900 to-blue-950 p-10 flex-col justify-between relative overflow-hidden text-white">
          <div className="absolute -top-24 -left-24 w-72 h-72 bg-blue-600/20 rounded-full blur-3xl pointer-events-none" />
          <div className="absolute -bottom-24 -right-24 w-72 h-72 bg-cyan-500/15 rounded-full blur-3xl pointer-events-none" />

          {/* Top Brand */}
          <div className="relative z-10">
            <Link to="/" className="inline-block" aria-label="NexStore Home">
              <Logo inverted size="lg" />
            </Link>
            <p className="mt-3 text-slate-300 text-sm leading-relaxed">
              {language === 'ar'
                ? 'متجرك المفضل لأقوى عروض الأجهزة الإلكترونية الذكية، الهواتف، واللابتوبات.'
                : 'Your destination for smart electronics, phones, and high-performance laptops.'}
            </p>
          </div>

          {/* Real Shopping Perks */}
          <div className="relative z-10 space-y-4 my-8">
            <div className="flex items-start gap-3.5 p-3.5 rounded-2xl bg-white/[0.05] border border-white/[0.08] backdrop-blur-sm">
              <div className="w-10 h-10 rounded-xl bg-blue-500/20 text-cyan-400 flex items-center justify-center shrink-0">
                <Tag className="w-5 h-5" />
              </div>
              <div>
                <h4 className="text-sm font-bold text-white">{t('perks.deals_title')}</h4>
                <p className="text-xs text-slate-300 mt-0.5 leading-relaxed">{t('perks.deals_desc')}</p>
              </div>
            </div>

            <div className="flex items-start gap-3.5 p-3.5 rounded-2xl bg-white/[0.05] border border-white/[0.08] backdrop-blur-sm">
              <div className="w-10 h-10 rounded-xl bg-emerald-500/20 text-emerald-400 flex items-center justify-center shrink-0">
                <Truck className="w-5 h-5" />
              </div>
              <div>
                <h4 className="text-sm font-bold text-white">{t('perks.delivery_title')}</h4>
                <p className="text-xs text-slate-300 mt-0.5 leading-relaxed">{t('perks.delivery_desc')}</p>
              </div>
            </div>

            <div className="flex items-start gap-3.5 p-3.5 rounded-2xl bg-white/[0.05] border border-white/[0.08] backdrop-blur-sm">
              <div className="w-10 h-10 rounded-xl bg-amber-500/20 text-amber-300 flex items-center justify-center shrink-0">
                <ShieldCheck className="w-5 h-5" />
              </div>
              <div>
                <h4 className="text-sm font-bold text-white">{t('perks.warranty_title')}</h4>
                <p className="text-xs text-slate-300 mt-0.5 leading-relaxed">{t('perks.warranty_desc')}</p>
              </div>
            </div>
          </div>

          {/* Bottom Link */}
          <div className="relative z-10 text-xs text-slate-400 border-t border-slate-800/80 pt-4 flex items-center justify-between">
            <Link to="/products" className="hover:text-white transition-colors underline-offset-4 hover:underline">
              {language === 'ar' ? 'تصفح كل المنتجات الآن ←' : 'Explore products →'}
            </Link>
            <span className="text-slate-500">NexStore © {new Date().getFullYear()}</span>
          </div>
        </div>

        {/* ── Right Side: Clean Login Form ── */}
        <div className="lg:col-span-7 p-6 sm:p-10 lg:p-12 flex flex-col justify-center bg-white relative">
          {/* Language Switcher in form corner */}
          <div className="absolute top-6 right-6 rtl:right-auto rtl:left-6">
            <button
              onClick={toggleLanguage}
              className="flex items-center gap-1.5 px-3 py-1 rounded-xl border border-slate-200 text-xs font-bold text-slate-600 hover:border-blue-500 hover:text-blue-600 transition-all select-none"
            >
              <Globe className="w-3.5 h-3.5 text-blue-600" />
              <span>{language === 'ar' ? 'English' : 'عربي'}</span>
            </button>
          </div>

          <div className="max-w-md w-full mx-auto">
            {/* Mobile Logo */}
            <div className="lg:hidden mb-6 text-center">
              <Link to="/" className="inline-block">
                <Logo size="md" />
              </Link>
            </div>

            {/* Error Banner */}
            {errorMessage && (
              <div className="mb-6 p-4 rounded-2xl bg-rose-50 border border-rose-200 text-rose-700 text-sm flex items-start gap-3">
                <div className="w-5 h-5 rounded-full bg-rose-200 text-rose-800 flex items-center justify-center shrink-0 mt-0.5 text-xs font-bold">
                  !
                </div>
                <div className="flex-1">
                  <p className="font-semibold">{language === 'ar' ? 'خطأ في تسجيل الدخول' : 'Sign-in Error'}</p>
                  <p className="text-xs text-rose-600 mt-0.5">{errorMessage}</p>
                </div>
              </div>
            )}

            {/* ── Step 2: Simple OTP Code ── */}
            {pendingEmail ? (
              <div className="space-y-6">
                <div>
                  <h1 className="text-2xl sm:text-3xl font-extrabold text-slate-900 tracking-tight">
                    {t('otp.title')}
                  </h1>
                  <p className="text-slate-500 text-sm mt-1.5">
                    {t('otp.subtitle')} <strong className="text-slate-800 font-semibold">{pendingEmail}</strong>.
                  </p>
                </div>

                {/* Dev Code Auto-Fill Pill */}
                {devOtp && (
                  <div className="p-3.5 rounded-2xl bg-amber-50 border border-amber-200 flex items-center justify-between text-xs text-amber-900">
                    <div className="flex items-center gap-2 font-medium">
                      <Sparkles className="w-4 h-4 text-amber-600 shrink-0" />
                      <span>
                        {t('otp.dev_code')} <strong className="font-bold tracking-widest text-sm text-slate-900">{devOtp}</strong>
                      </span>
                    </div>
                    <button
                      type="button"
                      onClick={() => {
                        setOtpDigits(devOtp.slice(0, 6).split(''))
                        otpInputRefs.current[5]?.focus()
                      }}
                      className="px-2.5 py-1 rounded-lg bg-amber-200 hover:bg-amber-300 font-semibold text-amber-950 transition-colors"
                    >
                      {t('otp.autofill')}
                    </button>
                  </div>
                )}

                <form onSubmit={handleVerifyOtp} className="space-y-6">
                  <div>
                    <div className="flex items-center justify-center gap-2 sm:gap-3" dir="ltr">
                      {otpDigits.map((digit, i) => (
                        <input
                          key={i}
                          ref={(el) => {
                            otpInputRefs.current[i] = el
                          }}
                          type="text"
                          inputMode="numeric"
                          pattern="[0-9]*"
                          maxLength={1}
                          value={digit}
                          onChange={(e) => handleOtpChange(i, e.target.value)}
                          onKeyDown={(e) => handleOtpKeyDown(i, e)}
                          className="w-11 h-14 sm:w-13 sm:h-16 text-center text-2xl font-black text-slate-900 rounded-xl border-2 border-slate-200 bg-slate-50/60 focus:bg-white focus:border-blue-600 focus:ring-4 focus:ring-blue-100 transition-all outline-none"
                        />
                      ))}
                    </div>
                  </div>

                  <button
                    type="submit"
                    disabled={isLoading || otpDigits.join('').length !== 6}
                    className="w-full py-4 px-6 rounded-2xl bg-gradient-to-r from-blue-600 to-indigo-600 hover:from-blue-700 hover:to-indigo-700 text-white font-bold text-base shadow-lg shadow-blue-500/25 transition-all duration-200 disabled:opacity-50 disabled:cursor-not-allowed hover:-translate-y-0.5 flex items-center justify-center gap-2"
                  >
                    {isLoading ? (
                      <span className="flex items-center gap-2">
                        <span className="w-5 h-5 border-2 border-white border-t-transparent rounded-full animate-spin" />
                        {t('otp.btn_verifying')}
                      </span>
                    ) : (
                      <>
                        <CheckCircle2 className="w-5 h-5" />
                        {t('otp.btn_verify')}
                      </>
                    )}
                  </button>
                </form>

                <div className="flex flex-col sm:flex-row items-center justify-between gap-3 pt-4 border-t border-slate-100 text-xs">
                  <button
                    type="button"
                    onClick={() => {
                      setPendingEmail('')
                      setDevOtp(null)
                      setErrorMessage('')
                    }}
                    className="text-slate-500 hover:text-slate-800 font-semibold flex items-center gap-1.5 transition-colors"
                  >
                    <RotateCcw className="w-3.5 h-3.5" />
                    {t('otp.change_email')}
                  </button>

                  <button
                    type="button"
                    disabled={resendCooldown > 0}
                    onClick={async () => {
                      try {
                        const challenge = await authService.login({
                          email: pendingEmail,
                          password: form.password,
                        })
                        if (challenge.devOtp) setDevOtp(challenge.devOtp)
                        setResendCooldown(60)
                        toast.success(language === 'ar' ? 'تم إرسال كود جديد!' : 'New code sent!')
                      } catch {
                        toast.error(language === 'ar' ? 'تعذر إعادة الإرسال حالياً.' : 'Could not resend code.')
                      }
                    }}
                    className="text-blue-600 hover:text-blue-700 font-semibold disabled:text-slate-400 disabled:cursor-not-allowed transition-colors"
                  >
                    {resendCooldown > 0 ? `${t('otp.resend_in')} ${resendCooldown}s` : t('otp.resend')}
                  </button>
                </div>
              </div>
            ) : (
              /* ── Step 1: Clean Shopping Login ── */
              <div className="space-y-6">
                <div>
                  <h1 className="text-2xl sm:text-3xl font-extrabold text-slate-900 tracking-tight">
                    {t('login.title')}
                  </h1>
                  <p className="text-slate-500 text-sm mt-1.5">
                    {t('login.subtitle')}
                  </p>
                </div>

                {/* Quick Demo Helper */}
                <div className="p-3 rounded-2xl bg-slate-50 border border-slate-200/80 flex items-center justify-between">
                  <span className="text-xs text-slate-600 font-medium flex items-center gap-1.5">
                    <Sparkles className="w-3.5 h-3.5 text-blue-600" />
                    {t('login.quick_test')}
                  </span>
                  <button
                    type="button"
                    onClick={fillDemoAdmin}
                    className="text-xs font-semibold px-2.5 py-1 rounded-lg bg-blue-100 text-blue-700 hover:bg-blue-200 transition-colors"
                  >
                    {t('login.demo_admin')}
                  </button>
                </div>

                <form onSubmit={handleSubmit} className="space-y-5">
                  {/* Email */}
                  <div>
                    <label className="block text-xs font-bold text-slate-700 uppercase tracking-wider mb-1.5">
                      {t('login.email')}
                    </label>
                    <div className="relative">
                      <Mail className="absolute left-4 rtl:left-auto rtl:right-4 top-1/2 -translate-y-1/2 w-4 h-4 text-slate-400" />
                      <input
                        type="email"
                        required
                        autoComplete="email"
                        value={form.email}
                        onChange={(e) => setForm({ ...form, email: e.target.value })}
                        placeholder="you@example.com"
                        className="w-full rounded-2xl border border-slate-200 bg-slate-50/50 py-3.5 pl-11 rtl:pl-4 rtl:pr-11 pr-4 text-sm text-slate-900 placeholder-slate-400 transition-all focus:border-blue-600 focus:bg-white focus:outline-none focus:ring-4 focus:ring-blue-100"
                      />
                    </div>
                  </div>

                  {/* Password */}
                  <div>
                    <label className="block text-xs font-bold text-slate-700 uppercase tracking-wider mb-1.5">
                      {t('login.password')}
                    </label>
                    <div className="relative">
                      <Lock className="absolute left-4 rtl:left-auto rtl:right-4 top-1/2 -translate-y-1/2 w-4 h-4 text-slate-400" />
                      <input
                        type={showPass ? 'text' : 'password'}
                        required
                        autoComplete="current-password"
                        value={form.password}
                        onChange={(e) => setForm({ ...form, password: e.target.value })}
                        placeholder="••••••••"
                        className="w-full rounded-2xl border border-slate-200 bg-slate-50/50 py-3.5 pl-11 rtl:pl-11 rtl:pr-11 pr-11 text-sm text-slate-900 placeholder-slate-400 transition-all focus:border-blue-600 focus:bg-white focus:outline-none focus:ring-4 focus:ring-blue-100"
                      />
                      <button
                        type="button"
                        onClick={() => setShowPass(!showPass)}
                        className="absolute right-4 rtl:right-auto rtl:left-4 top-1/2 -translate-y-1/2 text-slate-400 hover:text-slate-600 p-1"
                        aria-label={showPass ? 'Hide password' : 'Show password'}
                      >
                        {showPass ? <EyeOff className="w-4 h-4" /> : <Eye className="w-4 h-4" />}
                      </button>
                    </div>
                  </div>

                  {/* Remember Me */}
                  <div className="flex items-center justify-between text-sm">
                    <label className="flex items-center gap-2 cursor-pointer select-none">
                      <input
                        type="checkbox"
                        checked={rememberMe}
                        onChange={(e) => setRememberMe(e.target.checked)}
                        className="w-4 h-4 rounded border-slate-300 text-blue-600 focus:ring-blue-500"
                      />
                      <span className="text-slate-600 text-xs font-medium">{t('login.remember_me')}</span>
                    </label>
                  </div>

                  {/* Sign In Button */}
                  <button
                    type="submit"
                    disabled={isLoading}
                    className="w-full py-4 px-6 rounded-2xl bg-gradient-to-r from-blue-600 to-indigo-600 hover:from-blue-700 hover:to-indigo-700 text-white font-bold text-base shadow-lg shadow-blue-500/25 transition-all duration-200 disabled:opacity-50 disabled:cursor-not-allowed hover:-translate-y-0.5 flex items-center justify-center gap-2"
                  >
                    {isLoading ? (
                      <span className="flex items-center gap-2">
                        <span className="w-5 h-5 border-2 border-white border-t-transparent rounded-full animate-spin" />
                        {t('login.btn_submitting')}
                      </span>
                    ) : (
                      <>
                        {t('login.btn_submit')} <ArrowIcon className="w-4 h-4" />
                      </>
                    )}
                  </button>
                </form>

                {/* Footer Link */}
                <p className="text-center text-xs text-slate-500 pt-4 border-t border-slate-100">
                  {t('login.no_account')}{' '}
                  <Link to="/register" className="text-blue-600 font-bold hover:text-blue-700 transition-colors">
                    {t('login.create_account')}
                  </Link>
                </p>
              </div>
            )}
          </div>
        </div>
      </div>
    </div>
  )
}
