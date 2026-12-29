import { cn } from 'cn'

const base =
  'flex min-h-9 items-center gap-3 rounded-[2px] border px-3 font-medium tracking-[0.025em] outline-none focus-visible:ring-[3px] focus-visible:ring-ring'

// The row of the current page stands out from the menu behind it.
export function rowStyles(isCurrent: boolean, className?: string) {
  const look = isCurrent ? 'bg-background text-primary-text' : 'border-transparent hover:bg-accent'

  return cn(base, look, className)
}
