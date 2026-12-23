import { useEffect, useState, type FormEvent } from 'react'
import toast from 'react-hot-toast'
import { CheckCircle2, Clock3, Store, Upload } from 'lucide-react'
import { categoryService } from '../../services/categoryService'
import { sellerService } from '../../services/sellerService'
import type { Category, Product, SellerProfile } from '../../types'
import { useLanguage } from '../../context/LanguageContext'
import { getProductImageUrl } from '../../utils/getProductImageUrl'

export default function SellerCenterPage() {
  const { formatPrice } = useLanguage()
  const [profile, setProfile] = useState<SellerProfile | null>(null)
  const [products, setProducts] = useState<Product[]>([])
  const [categories, setCategories] = useState<Category[]>([])
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)

  useEffect(() => {
    Promise.all([sellerService.getMine(), categoryService.getAll()])
      .then(async ([seller, categoryList]) => {
        setProfile(seller)
        setCategories(categoryList)
        if (seller?.status === 'Approved') setProducts(await sellerService.getProducts())
      })
      .catch(() => toast.error('Could not load your seller center.'))
      .finally(() => setLoading(false))
  }, [])

  const apply = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    const data = new FormData(event.currentTarget)
    setSaving(true)
    try {
      const result = await sellerService.apply(String(data.get('businessName')), String(data.get('description') || ''))
      setProfile(result)
      toast.success('Application submitted for review.')
    } catch (error: any) {
      toast.error(error.response?.data?.message ?? 'Could not submit your application.')
    } finally {
      setSaving(false)
    }
  }

  const addProduct = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    const form = event.currentTarget
    const data = new FormData(form)
    setSaving(true)
    try {
      const product = await sellerService.addProduct(data)
      setProducts((current) => [product, ...current])
      form.reset()
      toast.success('Product submitted. It will appear after approval.')
    } catch (error: any) {
      toast.error(error.response?.data?.message ?? 'Could not submit product.')
    } finally {
      setSaving(false)
    }
  }

  if (loading) return <div className="mx-auto max-w-5xl px-4 py-20 text-center text-gray-500">Loading seller center…</div>

  return (
    <main className="mx-auto max-w-5xl px-4 py-10 sm:px-6">
      <div className="mb-8 flex items-center gap-3">
        <div className="rounded-2xl bg-blue-100 p-3 text-blue-700"><Store className="h-6 w-6" /></div>
        <div><h1 className="text-3xl font-bold text-gray-900">Seller Center</h1><p className="mt-1 text-gray-500">Apply to sell and manage your product listings.</p></div>
      </div>

      {(!profile || profile.status === 'Rejected') && <section className="rounded-2xl border border-gray-200 bg-white p-6 shadow-sm">
        <h2 className="mb-5 text-xl font-semibold">{profile ? 'Reapply to become a seller' : 'Apply to become a seller'}</h2>
        <form onSubmit={apply} className="grid gap-4 md:max-w-2xl">
          <label className="grid gap-1.5 text-sm font-medium">Business name<input name="businessName" required maxLength={120} className="rounded-xl border border-gray-300 px-3 py-2.5 font-normal" /></label>
          <label className="grid gap-1.5 text-sm font-medium">About your business<textarea name="description" maxLength={1000} rows={4} className="rounded-xl border border-gray-300 px-3 py-2.5 font-normal" /></label>
          <button disabled={saving} className="btn-primary w-fit disabled:opacity-60">{saving ? 'Submitting…' : 'Submit application'}</button>
        </form>
      </section>}

      {profile?.status !== 'Approved' && profile && <section className="rounded-2xl border border-amber-200 bg-amber-50 p-6">
        <div className="flex items-center gap-3"><Clock3 className="h-6 w-6 text-amber-700"/><div><h2 className="font-semibold text-gray-900">Application {profile.status.toLowerCase()}</h2><p className="mt-1 text-sm text-gray-600">{profile.status === 'Rejected' ? 'Your application was declined. You can update your business details and submit again below.' : 'An administrator will review your seller application. Product listing tools unlock after approval.'}</p></div></div>
      </section>}

      {profile?.status === 'Approved' && <>
        <section className="mb-8 rounded-2xl border border-green-200 bg-green-50 p-5">
          <div className="flex items-center gap-3"><CheckCircle2 className="h-6 w-6 text-green-700"/><div><h2 className="font-semibold text-gray-900">{profile.businessName} is approved</h2><p className="text-sm text-gray-600">New products are reviewed before customers can see them.</p></div></div>
        </section>
        <section className="mb-10 rounded-2xl border border-gray-200 bg-white p-6 shadow-sm">
          <h2 className="mb-5 text-xl font-semibold">Add a product</h2>
          <form onSubmit={addProduct} className="grid gap-4 md:grid-cols-2">
            <label className="grid gap-1.5 text-sm font-medium">Product name<input name="name" required maxLength={150} className="rounded-xl border border-gray-300 px-3 py-2.5 font-normal" /></label>
            <label className="grid gap-1.5 text-sm font-medium">Price<input name="price" type="number" min="0.01" step="0.01" required className="rounded-xl border border-gray-300 px-3 py-2.5 font-normal" /></label>
            <label className="grid gap-1.5 text-sm font-medium">Available quantity<input name="stockQuantity" type="number" min="0" max="1000000" defaultValue="1" required className="rounded-xl border border-gray-300 px-3 py-2.5 font-normal" /></label>
            <label className="grid gap-1.5 text-sm font-medium">Category<select name="categoryId" required defaultValue="" className="rounded-xl border border-gray-300 px-3 py-2.5 font-normal"><option value="" disabled>Select category</option>{categories.map((category) => <option key={category.id} value={category.id}>{category.name}</option>)}</select></label>
            <label className="grid gap-1.5 text-sm font-medium">Product image <span className="flex items-center gap-2 rounded-xl border border-gray-300 px-3 py-2"><Upload className="h-4 w-4 text-gray-500"/><input name="image" type="file" accept="image/*" className="min-w-0 text-sm font-normal" /></span></label>
            <label className="grid gap-1.5 text-sm font-medium md:col-span-2">Description<textarea name="description" maxLength={2000} required rows={4} className="rounded-xl border border-gray-300 px-3 py-2.5 font-normal" /></label>
            <button disabled={saving} className="btn-primary w-fit disabled:opacity-60">{saving ? 'Submitting…' : 'Submit for review'}</button>
          </form>
        </section>
        <section>
          <h2 className="mb-4 text-xl font-semibold">Your listings</h2>
          {products.length === 0 ? <p className="rounded-xl bg-gray-50 p-6 text-gray-500">You have not submitted any products yet.</p> : <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">{products.map((product) => <article key={product.id} className="overflow-hidden rounded-2xl border border-gray-200 bg-white">
            {product.imageUrl && <img src={getProductImageUrl(product.imageUrl)} alt={product.name} className="h-44 w-full object-cover" />}
            <div className="p-4"><div className="flex items-start justify-between gap-2"><h3 className="font-semibold">{product.name}</h3><span className={`shrink-0 rounded-full px-2.5 py-1 text-xs font-medium ${product.isApproved ? 'bg-green-100 text-green-800' : 'bg-amber-100 text-amber-800'}`}>{product.isApproved ? 'Approved' : 'Pending review'}</span></div><p className="mt-2 line-clamp-2 text-sm text-gray-500">{product.description}</p><p className="mt-3 font-bold text-[#204bc2]">{formatPrice(product.price)}</p><p className="mt-1 text-xs text-gray-500">Available: {product.stockQuantity}</p></div>
          </article>)}</div>}
        </section>
      </>}
    </main>
  )
}
