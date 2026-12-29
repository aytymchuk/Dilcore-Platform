import { Button } from '@/shared/ui/button'

export function CancelledState({ onRetry }: { onRetry: () => void }) {
  return (
    <div role="status" className="flex flex-col items-center gap-3 py-12 text-center">
      <p className="text-muted-foreground">You cancelled this request.</p>
      <Button type="button" onClick={onRetry}>
        Try again
      </Button>
    </div>
  )
}
