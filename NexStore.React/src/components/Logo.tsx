interface LogoProps {
  size?: 'sm' | 'md' | 'lg' | 'xl'
  showText?: boolean
  inverted?: boolean
  className?: string
}

export function LogoIcon({
  inverted = false,
  className = '',
}: {
  size?: number
  inverted?: boolean
  className?: string
}) {
  return (
    <img
      src={inverted ? '/figma-icons/logo-mark-inverted.svg' : '/figma-icons/logo-mark.svg'}
      alt=""
      className={`block shrink-0 transition-transform duration-200 group-hover:scale-[1.03] ${className}`}
    />
  )
}

export function Logo({
  size = 'md',
  showText = true,
  inverted = false,
  className = '',
}: LogoProps) {
  const textSizes = {
    sm: 'text-[20px] leading-[26px]',
    md: 'text-[25px] leading-[32px]',
    lg: 'text-[28px] leading-[34px]',
    xl: 'text-[32px] leading-[38px]',
  }

  return (
    <div
      dir="ltr"
      className={`group inline-flex items-center gap-[7px] select-none ${className}`}
    >
      <LogoIcon inverted={inverted} />
      {showText && (
        <span className="relative inline-flex items-start">
          <span
            className={`font-latin font-bold tracking-normal ${textSizes[size]} ${
              inverted ? 'text-white' : 'text-[#15202c]'
            }`}
          >
            NexStore
          </span>
          <span
            className="ml-[3px] mt-[2px] inline-block h-[5px] w-[5px] shrink-0 rounded-[3px] bg-[#daed87]"
            aria-hidden="true"
          />
        </span>
      )}
    </div>
  )
}
