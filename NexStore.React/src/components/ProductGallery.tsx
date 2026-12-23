import { useEffect, useState } from 'react'
import { ChevronLeft, ChevronRight, ShoppingBag } from 'lucide-react'
import { getProductImageUrl } from '../utils/getProductImageUrl'
import { useLanguage } from '../context/LanguageContext'

interface Props {
  images: string[]
  alt: string
}

export function ProductGallery({ images, alt }: Props) {
  const { isRTL } = useLanguage()
  const [active, setActive] = useState(0)

  useEffect(() => {
    setActive(0)
  }, [images.join('|')])

  if (images.length === 0) {
    return (
      <div className="flex aspect-[4/3] sm:aspect-[16/11] w-full items-center justify-center rounded-[16px] border border-[#d6dcd8] bg-white text-[#c8d2d9]">
        <ShoppingBag className="h-20 w-20" />
      </div>
    )
  }

  const go = (delta: number) => setActive((i) => (i + delta + images.length) % images.length)
  const PrevIcon = isRTL ? ChevronRight : ChevronLeft
  const NextIcon = isRTL ? ChevronLeft : ChevronRight

  return (
    <div className="space-y-3">
      <div className="group relative aspect-[4/3] sm:aspect-[16/11] overflow-hidden rounded-[16px] border border-[#d6dcd8] bg-white">
        <img
          key={images[active]}
          src={getProductImageUrl(images[active])}
          alt={`${alt} ${active + 1}`}
          className="h-full w-full object-contain sm:object-cover animate-[fadeIn_0.25s_ease]"
        />

        {images.length > 1 && (
          <>
            <button
              type="button"
              onClick={() => go(-1)}
              aria-label="Previous image"
              className="absolute top-1/2 -translate-y-1/2 start-3 flex h-10 w-10 items-center justify-center rounded-full bg-white/90 text-[#15202c] shadow-sm opacity-90 sm:opacity-0 sm:group-hover:opacity-100 transition-opacity hover:bg-white"
            >
              <PrevIcon className="h-5 w-5" />
            </button>
            <button
              type="button"
              onClick={() => go(1)}
              aria-label="Next image"
              className="absolute top-1/2 -translate-y-1/2 end-3 flex h-10 w-10 items-center justify-center rounded-full bg-white/90 text-[#15202c] shadow-sm opacity-90 sm:opacity-0 sm:group-hover:opacity-100 transition-opacity hover:bg-white"
            >
              <NextIcon className="h-5 w-5" />
            </button>
            <span
              dir="ltr"
              className="absolute bottom-3 end-3 rounded-full bg-[#122130]/75 px-2.5 py-1 text-xs font-bold text-white"
            >
              {active + 1} / {images.length}
            </span>
          </>
        )}
      </div>

      {images.length > 1 && (
        <div className="flex gap-2.5 overflow-x-auto pb-1" role="tablist" aria-label="Product images">
          {images.map((url, idx) => (
            <button
              key={url + idx}
              type="button"
              role="tab"
              aria-selected={idx === active}
              onClick={() => setActive(idx)}
              className={`h-[72px] w-[72px] shrink-0 overflow-hidden rounded-[10px] border-2 bg-white transition-all ${
                idx === active
                  ? 'border-[#122130] shadow-sm'
                  : 'border-[#d6dcd8] opacity-75 hover:opacity-100 hover:border-[#9eadb8]'
              }`}
            >
              <img
                src={getProductImageUrl(url)}
                alt=""
                loading="lazy"
                className="h-full w-full object-cover"
              />
            </button>
          ))}
        </div>
      )}
    </div>
  )
}
