import { Button } from '@/shared/ui/button'

export function ErrorState({ message, onRetry }: { message: string; onRetry: () => void }) {
  return (
    <div role="alert" className="flex flex-col items-center gap-3 py-12 text-center">
      <h2 className="text-xl font-semibold">Something did not work</h2>
      <p className="text-muted-foreground">{message}</p>
      <Button onClick={onRetry}>Try again</Button>
    </div>
  )
}
