import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { Mail, Lock, User, Phone, MapPin, Eye, EyeOff, Sparkles, CheckCircle2, ShieldCheck, Truck, Tag, Globe, ArrowRight, ArrowLeft } from 'lucide-react'
import { authService } from '../../services/authService'
import { useLanguage } from '../../context/LanguageContext'
import { Logo } from '../../components/Logo'
import toast from 'react-hot-toast'

interface FormState {
  name: string
  email: string
  password: string
  confirmPassword: string
  address: string
  city: string
  phoneNumber: string
}

export default function RegisterPage() {
  const navigate = useNavigate()
  const { t, language, isRTL, toggleLanguage } = useLanguage()

  const [form, setForm] = useState<FormState>({
    name: '',
    email: '',
    password: '',
    confirmPassword: '',
    address: '',
    city: '',
    phoneNumber: '',
  })
  const [showPass, setShowPass] = useState(false)
  const [isLoading, setIsLoading] = useState(false)
  const [step, setStep] = useState<'register' | 'otp'>('register')
  const [otp, setOtp] = useState('')
  const [devOtp, setDevOtp] = useState<string | null>(null)
  const [isVerifying, setIsVerifying] = useState(false)
  const [errorMessage, setErrorMessage] = useState('')

  const handleRegister = async (e: React.FormEvent) => {
    e.preventDefault()
    setErrorMessage('')

    if (form.password !== form.confirmPassword) {
      const msg = language === 'ar' ? 'كلمات المرور غير متطابقة' : 'Passwords do not match'
      setErrorMessage(msg)
      toast.error(msg)
      return
    }

    setIsLoading(true)
    try {
      const result = await authService.register({
        name: form.name.trim(),
        email: form.email.trim(),
        password: form.password,
        address: form.address.trim(),
        city: form.city.trim(),
        phoneNumber: form.phoneNumber.trim(),
      })

      if (result.devOtp) {
        setDevOtp(result.devOtp)
      }

      toast.success(language === 'ar' ? 'تم إنشاء الحساب! يرجى تأكيد الرمز.' : 'Account created! Please verify.')
      setStep('otp')
    } catch (err: any) {
      const errors = err?.response?.data
      let msg = language === 'ar' ? 'فشل إنشاء الحساب' : 'Registration failed'
      if (Array.isArray(errors)) {
        msg = errors[0]?.description || msg
      } else if (typeof errors === 'string') {
        msg = errors
      } else if (errors?.message) {
        msg = errors.message
      }
      setErrorMessage(msg)
      toast.error(msg)
    } finally {
      setIsLoading(false)
    }
  }

  const handleVerifyOtp = async (e: React.FormEvent) => {
    e.preventDefault()
    setIsVerifying(true)
    setErrorMessage('')
    try {
      await authService.verifyOtp(form.email.trim(), otp.trim())
      toast.success(language === 'ar' ? 'تم تأكيد الحساب بنجاح! يمكنك الدخول الآن.' : 'Account verified! You can now log in.')
      navigate('/login')
    } catch {
      const msg = language === 'ar' ? 'كود التحقق غير صحيح أو منتهي' : 'Invalid or expired code'
      setErrorMessage(msg)
      toast.error(msg)
    } finally {
      setIsVerifying(false)
    }
  }

  const ArrowIcon = isRTL ? ArrowLeft : ArrowRight

  return (
    <div className="min-h-[calc(100vh-4rem)] flex items-center justify-center p-4 sm:p-6 lg:p-8">
      <div className="w-full max-w-5xl rounded-3xl overflow-hidden shadow-2xl border border-slate-200/80 bg-white grid lg:grid-cols-12 min-h-[600px]">
        {/* ── Left Side: Shopping Showcase (Desktop) ── */}
        <div className="hidden lg:flex lg:col-span-5 bg-gradient-to-br from-slate-950 via-slate-900 to-blue-950 p-10 flex-col justify-between relative overflow-hidden text-white">
          <div className="absolute -top-24 -left-24 w-72 h-72 bg-blue-600/20 rounded-full blur-3xl pointer-events-none" />
          <div className="absolute -bottom-24 -right-24 w-72 h-72 bg-cyan-500/15 rounded-full blur-3xl pointer-events-none" />

          <div className="relative z-10">
            <Link to="/" className="inline-block" aria-label="NexStore Home">
              <Logo inverted size="lg" />
            </Link>
            <p className="mt-3 text-slate-300 text-sm leading-relaxed">
              {language === 'ar'
                ? 'انضم إلى آلاف العملاء واستمتع بأقوى العروض الحصرية مع التوصيل السريع وضمان رسمي معتمد.'
                : 'Join thousands of customers enjoying exclusive tech deals, fast doorstep shipping, and certified warranties.'}
            </p>
          </div>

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

          <div className="relative z-10 text-xs text-slate-400 border-t border-slate-800/80 pt-4 flex items-center justify-between">
            <Link to="/products" className="hover:text-white transition-colors underline-offset-4 hover:underline">
              {language === 'ar' ? 'تصفح أحدث المنتجات ←' : 'Browse latest products →'}
            </Link>
            <span className="text-slate-500">NexStore © {new Date().getFullYear()}</span>
          </div>
        </div>

        {/* ── Right Side: Register Form ── */}
        <div className="lg:col-span-7 p-6 sm:p-10 lg:p-12 flex flex-col justify-center bg-white relative">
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
            <div className="lg:hidden mb-6 text-center">
              <Link to="/" className="inline-block">
                <Logo size="md" />
              </Link>
            </div>

            {errorMessage && (
              <div className="mb-6 p-4 rounded-2xl bg-rose-50 border border-rose-200 text-rose-700 text-sm flex items-start gap-3">
                <div className="w-5 h-5 rounded-full bg-rose-200 text-rose-800 flex items-center justify-center shrink-0 mt-0.5 text-xs font-bold">
                  !
                </div>
                <div className="flex-1">
                  <p className="font-semibold">{language === 'ar' ? 'خطأ' : 'Error'}</p>
                  <p className="text-xs text-rose-600 mt-0.5">{errorMessage}</p>
                </div>
              </div>
            )}

            {step === 'otp' ? (
              <div className="space-y-6">
                <div>
                  <h1 className="text-2xl sm:text-3xl font-extrabold text-slate-900 tracking-tight">
                    {t('otp.title')}
                  </h1>
                  <p className="text-slate-500 text-sm mt-1.5">
                    {t('otp.subtitle')} <strong className="text-slate-800 font-semibold">{form.email}</strong>.
                  </p>
                </div>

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
                      onClick={() => setOtp(devOtp)}
                      className="px-2.5 py-1 rounded-lg bg-amber-200 hover:bg-amber-300 font-semibold text-amber-950 transition-colors"
                    >
                      {t('otp.autofill')}
                    </button>
                  </div>
                )}

                <form onSubmit={handleVerifyOtp} className="space-y-5">
                  <div>
                    <input
                      type="text"
                      maxLength={6}
                      value={otp}
                      onChange={(e) => setOtp(e.target.value.replace(/\D/g, ''))}
                      placeholder="000000"
                      className="w-full text-center text-3xl font-black tracking-widest py-3.5 rounded-2xl border-2 border-slate-200 bg-slate-50 focus:bg-white focus:border-blue-600 focus:ring-4 focus:ring-blue-100 outline-none"
                      required
                    />
                  </div>

                  <button
                    type="submit"
                    disabled={isVerifying || otp.length !== 6}
                    className="w-full py-4 px-6 rounded-2xl bg-gradient-to-r from-blue-600 to-indigo-600 hover:from-blue-700 hover:to-indigo-700 text-white font-bold text-base shadow-lg shadow-blue-500/25 transition-all duration-200 disabled:opacity-50 disabled:cursor-not-allowed hover:-translate-y-0.5 flex items-center justify-center gap-2"
                  >
                    {isVerifying ? (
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

                <div className="text-center pt-4 border-t border-slate-100">
                  <button
                    type="button"
                    onClick={async () => {
                      try {
                        await authService.resendVerification(form.email)
                        toast.success(language === 'ar' ? 'تمت إعادة إرسال الكود!' : 'Code resent!')
                      } catch {
                        toast.error(language === 'ar' ? 'تعذر إعادة الإرسال.' : 'Could not resend code.')
                      }
                    }}
                    className="text-xs font-semibold text-blue-600 hover:text-blue-700 transition-colors"
                  >
                    {t('otp.resend')}
                  </button>
                </div>
              </div>
            ) : (
              <div className="space-y-6">
                <div>
                  <h1 className="text-2xl sm:text-3xl font-extrabold text-slate-900 tracking-tight">
                    {t('reg.title')}
                  </h1>
                  <p className="text-slate-500 text-sm mt-1.5">
                    {t('reg.subtitle')}
                  </p>
                </div>

                <form onSubmit={handleRegister} className="space-y-4">
                  {/* Name */}
                  <div>
                    <label className="block text-xs font-bold text-slate-700 uppercase tracking-wider mb-1.5">
                      {t('reg.name')}
                    </label>
                    <div className="relative">
                      <User className="absolute left-4 rtl:left-auto rtl:right-4 top-1/2 -translate-y-1/2 w-4 h-4 text-slate-400" />
                      <input
                        type="text"
                        required
                        maxLength={100}
                        value={form.name}
                        onChange={(e) => setForm({ ...form, name: e.target.value })}
                        placeholder={language === 'ar' ? 'محمد أحمد' : 'John Doe'}
                        className="w-full rounded-2xl border border-slate-200 bg-slate-50/50 py-3 pl-11 rtl:pl-4 rtl:pr-11 pr-4 text-sm text-slate-900 placeholder-slate-400 transition-all focus:border-blue-600 focus:bg-white focus:outline-none focus:ring-4 focus:ring-blue-100"
                      />
                    </div>
                  </div>

                  {/* Email & Phone */}
                  <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                    <div>
                      <label className="block text-xs font-bold text-slate-700 uppercase tracking-wider mb-1.5">
                        {t('login.email')}
                      </label>
                      <div className="relative">
                        <Mail className="absolute left-3.5 rtl:left-auto rtl:right-3.5 top-1/2 -translate-y-1/2 w-4 h-4 text-slate-400" />
                        <input
                          type="email"
                          required
                          value={form.email}
                          onChange={(e) => setForm({ ...form, email: e.target.value })}
                          placeholder="you@example.com"
                          className="w-full rounded-2xl border border-slate-200 bg-slate-50/50 py-3 pl-10 rtl:pl-3 rtl:pr-10 pr-3 text-sm text-slate-900 placeholder-slate-400 transition-all focus:border-blue-600 focus:bg-white focus:outline-none focus:ring-4 focus:ring-blue-100"
                        />
                      </div>
                    </div>

                    <div>
                      <label className="block text-xs font-bold text-slate-700 uppercase tracking-wider mb-1.5">
                        {t('reg.phone')}
                      </label>
                      <div className="relative">
                        <Phone className="absolute left-3.5 rtl:left-auto rtl:right-3.5 top-1/2 -translate-y-1/2 w-4 h-4 text-slate-400" />
                        <input
                          type="tel"
                          required
                          maxLength={20}
                          value={form.phoneNumber}
                          onChange={(e) => setForm({ ...form, phoneNumber: e.target.value })}
                          placeholder="+20 100 000 0000"
                          className="w-full rounded-2xl border border-slate-200 bg-slate-50/50 py-3 pl-10 rtl:pl-3 rtl:pr-10 pr-3 text-sm text-slate-900 placeholder-slate-400 transition-all focus:border-blue-600 focus:bg-white focus:outline-none focus:ring-4 focus:ring-blue-100"
                        />
                      </div>
                    </div>
                  </div>

                  {/* City & Address */}
                  <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                    <div>
                      <label className="block text-xs font-bold text-slate-700 uppercase tracking-wider mb-1.5">
                        {t('reg.city')}
                      </label>
                      <div className="relative">
                        <MapPin className="absolute left-3.5 rtl:left-auto rtl:right-3.5 top-1/2 -translate-y-1/2 w-4 h-4 text-slate-400" />
                        <input
                          type="text"
                          required
                          maxLength={100}
                          value={form.city}
                          onChange={(e) => setForm({ ...form, city: e.target.value })}
                          placeholder={language === 'ar' ? 'القاهرة' : 'Cairo'}
                          className="w-full rounded-2xl border border-slate-200 bg-slate-50/50 py-3 pl-10 rtl:pl-3 rtl:pr-10 pr-3 text-sm text-slate-900 placeholder-slate-400 transition-all focus:border-blue-600 focus:bg-white focus:outline-none focus:ring-4 focus:ring-blue-100"
                        />
                      </div>
                    </div>

                    <div>
                      <label className="block text-xs font-bold text-slate-700 uppercase tracking-wider mb-1.5">
                        {t('reg.address')}
                      </label>
                      <input
                        type="text"
                        required
                        maxLength={200}
                        value={form.address}
                        onChange={(e) => setForm({ ...form, address: e.target.value })}
                        placeholder={language === 'ar' ? 'شارع التحرير، الدقي' : 'Street, District'}
                        className="w-full rounded-2xl border border-slate-200 bg-slate-50/50 py-3 px-3.5 text-sm text-slate-900 placeholder-slate-400 transition-all focus:border-blue-600 focus:bg-white focus:outline-none focus:ring-4 focus:ring-blue-100"
                      />
                    </div>
                  </div>

                  {/* Password & Confirm */}
                  <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                    <div>
                      <label className="block text-xs font-bold text-slate-700 uppercase tracking-wider mb-1.5">
                        {t('login.password')}
                      </label>
                      <div className="relative">
                        <Lock className="absolute left-3.5 rtl:left-auto rtl:right-3.5 top-1/2 -translate-y-1/2 w-4 h-4 text-slate-400" />
                        <input
                          type={showPass ? 'text' : 'password'}
                          required
                          minLength={6}
                          value={form.password}
                          onChange={(e) => setForm({ ...form, password: e.target.value })}
                          placeholder="••••••••"
                          className="w-full rounded-2xl border border-slate-200 bg-slate-50/50 py-3 pl-10 rtl:pl-9 rtl:pr-10 pr-9 text-sm text-slate-900 placeholder-slate-400 transition-all focus:border-blue-600 focus:bg-white focus:outline-none focus:ring-4 focus:ring-blue-100"
                        />
                        <button
                          type="button"
                          onClick={() => setShowPass(!showPass)}
                          className="absolute right-3 rtl:right-auto rtl:left-3 top-1/2 -translate-y-1/2 text-slate-400 hover:text-slate-600"
                        >
                          {showPass ? <EyeOff className="w-3.5 h-3.5" /> : <Eye className="w-3.5 h-3.5" />}
                        </button>
                      </div>
                    </div>

                    <div>
                      <label className="block text-xs font-bold text-slate-700 uppercase tracking-wider mb-1.5">
                        {t('reg.confirm_password')}
                      </label>
                      <div className="relative">
                        <Lock className="absolute left-3.5 rtl:left-auto rtl:right-3.5 top-1/2 -translate-y-1/2 w-4 h-4 text-slate-400" />
                        <input
                          type="password"
                          required
                          value={form.confirmPassword}
                          onChange={(e) => setForm({ ...form, confirmPassword: e.target.value })}
                          placeholder="••••••••"
                          className="w-full rounded-2xl border border-slate-200 bg-slate-50/50 py-3 pl-10 rtl:pl-3 rtl:pr-10 pr-3 text-sm text-slate-900 placeholder-slate-400 transition-all focus:border-blue-600 focus:bg-white focus:outline-none focus:ring-4 focus:ring-blue-100"
                        />
                      </div>
                    </div>
                  </div>

                  {/* Submit Button */}
                  <button
                    type="submit"
                    disabled={isLoading}
                    className="w-full py-4 px-6 rounded-2xl bg-gradient-to-r from-blue-600 to-indigo-600 hover:from-blue-700 hover:to-indigo-700 text-white font-bold text-base shadow-lg shadow-blue-500/25 transition-all duration-200 disabled:opacity-50 disabled:cursor-not-allowed hover:-translate-y-0.5 mt-2 flex items-center justify-center gap-2"
                  >
                    {isLoading ? (
                      <span className="flex items-center gap-2">
                        <span className="w-5 h-5 border-2 border-white border-t-transparent rounded-full animate-spin" />
                        {language === 'ar' ? 'جارٍ إنشاء الحساب...' : 'Creating account...'}
                      </span>
                    ) : (
                      <>
                        {t('reg.btn_submit')} <ArrowIcon className="w-4 h-4" />
                      </>
                    )}
                  </button>
                </form>

                <p className="text-center text-xs text-slate-500 pt-4 border-t border-slate-100">
                  {t('reg.have_account')}{' '}
                  <Link to="/login" className="text-blue-600 font-bold hover:text-blue-700 transition-colors">
                    {t('reg.sign_in')}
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
