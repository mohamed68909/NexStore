export function getProductImageUrl(imageUrl?: string | null) {
  const normalized = imageUrl?.trim().replace(/\\/g, '/')

  if (!normalized) return ''
  if (/^https?:\/\//i.test(normalized) || normalized.startsWith('data:')) {
    return normalized
  }

  return normalized.startsWith('/') ? normalized : '/Images/Products/' + normalized
}
