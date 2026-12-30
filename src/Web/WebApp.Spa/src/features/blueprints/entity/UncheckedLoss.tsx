import { Button } from '@/shared/ui/button'

type Props = { message: string; onRetry?: () => void }

// Removing stays possible while it is not known who else loses something.
export function UncheckedLoss({ message, onRetry }: Props) {
  return (
    <div role="status" className="flex flex-col items-start gap-2 text-sm text-muted-foreground">
      <p>{message}</p>
      {onRetry && (
        <Button type="button" variant="outline" className="max-md:h-11" onClick={onRetry}>
          Check again
        </Button>
      )}
    </div>
  )
}
