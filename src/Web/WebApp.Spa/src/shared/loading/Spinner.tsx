import { cn } from 'cn'
import { Loader2Icon } from 'lucide-react'

// Decoration only: the text beside it says what is happening.
export function Spinner({ className }: { className?: string }) {
  return (
    <Loader2Icon
      aria-hidden
      data-slot="spinner"
      className={cn('size-4 animate-spin motion-reduce:animate-none', className)}
    />
  )
}
