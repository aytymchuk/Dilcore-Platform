import { Skeleton } from '@/shared/ui/skeleton'

export function LoadingState() {
  return (
    <div role="status" aria-label="Loading" className="space-y-3 py-4">
      <span className="sr-only">Loading</span>
      <Skeleton className="h-6 w-1/3" />
      <Skeleton className="h-4 w-full" />
      <Skeleton className="h-4 w-2/3" />
    </div>
  )
}
